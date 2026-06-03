using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using PRK2.Models;
using PRK2.Services;
using PRK2.ViewModels;

namespace PRK2.Views {
    public partial class ListPage : Page {
        private MainViewModel vm;
        private List<Topic> mapTopics;
        private List<string> completedTopics;

        private double mapMinX = double.MaxValue;
        private double mapMinY = double.MaxValue;
        private double mapMaxX = double.MinValue;
        private double mapMaxY = double.MinValue;

        private const double MapBackgroundTileSize = 512;
        private const double CenterNodeWidth = 220;
        private const double CenterNodeHeight = 88;
        private const double MainNodeWidth = 150;
        private const double MainNodeHeight = 80;
        private const double SubtopicNodeWidth = 130;
        private const double SubtopicNodeHeight = 60;

        private const double TopicRingRadius = 300;

        private static ImageSource topicPendingImage;
        private static ImageSource topicCompletedImage;
        private static ImageSource subtopicPendingImage;
        private static ImageSource subtopicCompletedImage;
        private static ImageSource mapRootImage;
        private const double SubtopicRingRadius = 115;
        private const double SubtopicSpreadRadians = Math.PI / 2.2;

        private const double MinMapZoom = 0.35;
        private const double MaxMapZoom = 2.5;
        private const double MapZoomStep = 1.12;

        private double mapZoom = 1.0;

        private readonly Dictionary<Topic, Rect> nodeRects = new Dictionary<Topic, Rect>();

        private bool isPanning;
        private Point panStartPoint;
        private double panStartHorizontalOffset;
        private double panStartVerticalOffset;

        private double mapCenterX;
        private double mapCenterY;

        public ListPage()
        {
            InitializeComponent();

            vm = new MainViewModel();
            DataContext = vm;

            mapTopics = new List<Topic>();
            completedTopics = ProgressService.Load(App.CurrentUser);

            ApplyRoleAccess();
            BuildMap();
            UpdateProgress();
        }

        private void ApplyRoleAccess()
        {
            bool isAdmin = App.CurrentUser.IsAdmin;

            if (EditTitleBox != null)
                EditTitleBox.IsReadOnly = !isAdmin;

            if (EditDescriptionBox != null)
                EditDescriptionBox.IsReadOnly = !isAdmin;

            if (EditExampleBox != null)
                EditExampleBox.IsReadOnly = !isAdmin;
        }

        private void BuildMap()
        {
            BuildMap(centerOnMap: true);
        }

        private void BuildMap(bool centerOnMap)
        {
            MapCanvas.Children.Clear();
            mapTopics.Clear();
            nodeRects.Clear();
            ResetMapBounds();

            mapCenterX = 700;
            mapCenterY = 520;

            AddRootTopicNode(mapCenterX, mapCenterY);

            int topicCount = vm.Topics.Count;
            if (topicCount == 0)
            {
                FinalizeMapSize();
                if (centerOnMap)
                    CenterOnPoint(mapCenterX, mapCenterY);
                return;
            }

            for (int i = 0; i < topicCount; i++)
            {
                double angle = 2 * Math.PI * i / topicCount - Math.PI / 2;
                double topicX = mapCenterX + TopicRingRadius * Math.Cos(angle);
                double topicY = mapCenterY + TopicRingRadius * Math.Sin(angle);

                AddLine(mapCenterX, mapCenterY, topicX, topicY);
                LayoutTopicBranch(vm.Topics[i], topicX, topicY, angle, depth: 0);
            }

            FinalizeMapSize();

            if (centerOnMap)
                CenterOnPoint(mapCenterX, mapCenterY);
        }

        private void LayoutTopicBranch(Topic topic, double centerX, double centerY, double outwardAngle, int depth)
        {
            mapTopics.Add(topic);
            int index = mapTopics.Count - 1;
            AddTopicNode(topic, index, centerX, centerY, depth);

            if (topic.Subtopics == null || topic.Subtopics.Count == 0)
                return;

            int childCount = topic.Subtopics.Count;
            double startAngle = outwardAngle - SubtopicSpreadRadians / 2;
            double step = childCount > 1 ? SubtopicSpreadRadians / (childCount - 1) : 0;

            for (int j = 0; j < childCount; j++)
            {
                double childAngle = childCount == 1 ? outwardAngle : startAngle + step * j;
                double childX = centerX + SubtopicRingRadius * Math.Cos(childAngle);
                double childY = centerY + SubtopicRingRadius * Math.Sin(childAngle);

                AddLine(centerX, centerY, childX, childY);
                LayoutTopicBranch(topic.Subtopics[j], childX, childY, childAngle, depth + 1);
            }
        }

        private void AddRootTopicNode(double centerX, double centerY)
        {
            if (vm.RootTopic == null)
                return;

            mapTopics.Add(vm.RootTopic);
            int index = mapTopics.Count - 1;

            double x = centerX - CenterNodeWidth / 2;
            double y = centerY - CenterNodeHeight / 2;

            bool completed = completedTopics.Contains(GetTopicKey(vm.RootTopic));

            var button = new Button
            {
                Tag = index,
                Width = CenterNodeWidth,
                Height = CenterNodeHeight,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent,
                Opacity = completed ? 1.0 : 0.95
            };

            RenderOptions.SetBitmapScalingMode(button, BitmapScalingMode.NearestNeighbor);

            ImageSource rootIcon = GetMapRootImage();
            if (rootIcon != null)
            {
                button.Background = new ImageBrush(rootIcon) { Stretch = Stretch.Uniform };
            }
            else
            {
                button.Background = Brushes.Black;
            }

            var titleBlock = new TextBlock
            {
                Text = vm.RootTopic.Title,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Foreground = Brushes.White,
                FontSize = 11,
                FontWeight = FontWeights.Bold
            };

            var layout = new Grid();
            layout.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 3, 6, 3),
                Margin = new Thickness(6, 0, 6, 4),
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = titleBlock
            });
            button.Content = layout;

            button.Click += TopicButton_Click;

            Canvas.SetLeft(button, x);
            Canvas.SetTop(button, y);
            MapCanvas.Children.Add(button);

            IncludeInMapBounds(x, y, CenterNodeWidth, CenterNodeHeight);
            nodeRects[vm.RootTopic] = new Rect(x, y, CenterNodeWidth, CenterNodeHeight);
        }

        private void AddTopicNode(Topic topic, int index, double centerX, double centerY, int depth)
        {
            bool completed = completedTopics.Contains(GetTopicKey(topic));
            bool isMainTopic = depth == 0;

            double width = isMainTopic ? MainNodeWidth : SubtopicNodeWidth;
            double height = isMainTopic ? MainNodeHeight : SubtopicNodeHeight;
            double x = centerX - width / 2;
            double y = centerY - height / 2;

            var button = new Button
            {
                Tag = index,
                Width = width,
                Height = height,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(4),
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent
            };

            ImageSource icon = GetNodeIcon(isMainTopic, completed);
            if (icon != null)
            {
                button.Background = new ImageBrush(icon) { Stretch = Stretch.Fill };
            }
            else if (completed)
            {
                button.Background = Brushes.ForestGreen;
            }
            else
            {
                button.Background = isMainTopic ? Brushes.Gold : Brushes.IndianRed;
            }

            button.Content = new TextBlock
            {
                Text = topic.Title,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Foreground = Brushes.White,
                FontSize = isMainTopic ? 12 : 11,
                FontWeight = FontWeights.SemiBold
            };

            button.Click += TopicButton_Click;

            Canvas.SetLeft(button, x);
            Canvas.SetTop(button, y);
            MapCanvas.Children.Add(button);

            IncludeInMapBounds(x, y, width, height);
            nodeRects[topic] = new Rect(x, y, width, height);
        }

        private void TopicButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null)
                return;

            int index = (int)button.Tag;
            vm.SelectedTopic = mapTopics[index];
        }

        private void ResetMapBounds()
        {
            mapMinX = double.MaxValue;
            mapMinY = double.MaxValue;
            mapMaxX = double.MinValue;
            mapMaxY = double.MinValue;
        }

        private void IncludeInMapBounds(double x, double y, double width, double height)
        {
            mapMinX = Math.Min(mapMinX, x);
            mapMinY = Math.Min(mapMinY, y);
            mapMaxX = Math.Max(mapMaxX, x + width);
            mapMaxY = Math.Max(mapMaxY, y + height);
        }

        private void FinalizeMapSize()
        {
            const double padding = 100;
            const double minWidth = 800;
            const double minHeight = 600;

            if (mapMinX == double.MaxValue)
            {
                MapCanvas.Width = minWidth;
                MapCanvas.Height = minHeight;
                ApplyMapBackground();
                return;
            }

            double offsetX = padding - mapMinX;
            double offsetY = padding - mapMinY;

            if (offsetX > 0 || offsetY > 0)
            {
                var elements = new List<UIElement>();
                foreach (UIElement child in MapCanvas.Children)
                    elements.Add(child);

                foreach (UIElement child in elements)
                {
                    if (child is Line line)
                    {
                        line.X1 += offsetX;
                        line.Y1 += offsetY;
                        line.X2 += offsetX;
                        line.Y2 += offsetY;
                    }
                    else
                    {
                        Canvas.SetLeft(child, Canvas.GetLeft(child) + offsetX);
                        Canvas.SetTop(child, Canvas.GetTop(child) + offsetY);
                    }
                }

                var shiftedRects = new Dictionary<Topic, Rect>();
                foreach (var pair in nodeRects)
                {
                    Rect r = pair.Value;
                    shiftedRects[pair.Key] = new Rect(r.X + offsetX, r.Y + offsetY, r.Width, r.Height);
                }

                nodeRects.Clear();
                foreach (var pair in shiftedRects)
                    nodeRects[pair.Key] = pair.Value;

                mapMaxX += offsetX;
                mapMaxY += offsetY;
                mapMinX += offsetX;
                mapMinY += offsetY;
                mapCenterX += offsetX;
                mapCenterY += offsetY;
            }

            MapCanvas.Width = Math.Max(minWidth, mapMaxX + padding);
            MapCanvas.Height = Math.Max(minHeight, mapMaxY + padding);
            ApplyMapBackground();
            ApplyMapZoom();
        }

        private void ApplyMapZoom()
        {
            MapCanvas.LayoutTransform = new ScaleTransform(mapZoom, mapZoom);
            MapScrollViewer.UpdateLayout();
            UpdateMapZoomText();
        }

        private void UpdateMapZoomText()
        {
            if (MapZoomText == null)
                return;

            MapZoomText.Text = string.Format("{0:0}%", mapZoom * 100);
        }

        private void ChangeMapZoom(double newZoom, Point anchorInViewer)
        {
            newZoom = Math.Max(MinMapZoom, Math.Min(MaxMapZoom, newZoom));

            if (Math.Abs(newZoom - mapZoom) < 0.0001)
                return;

            double ratio = newZoom / mapZoom;
            mapZoom = newZoom;

            ApplyMapZoom();

            double offsetX = (MapScrollViewer.HorizontalOffset + anchorInViewer.X) * ratio - anchorInViewer.X;
            double offsetY = (MapScrollViewer.VerticalOffset + anchorInViewer.Y) * ratio - anchorInViewer.Y;

            double maxOffsetX = Math.Max(0, MapScrollViewer.ExtentWidth - MapScrollViewer.ViewportWidth);
            double maxOffsetY = Math.Max(0, MapScrollViewer.ExtentHeight - MapScrollViewer.ViewportHeight);

            MapScrollViewer.ScrollToHorizontalOffset(Math.Max(0, Math.Min(offsetX, maxOffsetX)));
            MapScrollViewer.ScrollToVerticalOffset(Math.Max(0, Math.Min(offsetY, maxOffsetY)));
        }

        private Point GetMapZoomAnchorCenter()
        {
            return new Point(
                MapScrollViewer.ViewportWidth / 2,
                MapScrollViewer.ViewportHeight / 2);
        }

        private void MapScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            Point anchor = e.GetPosition(MapScrollViewer);
            double newZoom = e.Delta > 0 ? mapZoom * MapZoomStep : mapZoom / MapZoomStep;
            ChangeMapZoom(newZoom, anchor);
            e.Handled = true;
        }

        private void MapZoomIn_Click(object sender, RoutedEventArgs e)
        {
            ChangeMapZoom(mapZoom * MapZoomStep, GetMapZoomAnchorCenter());
        }

        private void MapZoomOut_Click(object sender, RoutedEventArgs e)
        {
            ChangeMapZoom(mapZoom / MapZoomStep, GetMapZoomAnchorCenter());
        }

        private void ApplyMapBackground()
        {
            string path = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Resources",
                "Map",
                "map_background.png");

            if (!File.Exists(path))
            {
                MapCanvas.Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x12, 0x20));
                return;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();

            MapCanvas.Background = new ImageBrush(image)
            {
                TileMode = TileMode.Tile,
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, MapBackgroundTileSize, MapBackgroundTileSize),
                Stretch = Stretch.Fill
            };
        }

        private void MapScrollViewer_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject source && IsMapNode(source))
                return;

            isPanning = true;
            panStartPoint = e.GetPosition(MapScrollViewer);
            panStartHorizontalOffset = MapScrollViewer.HorizontalOffset;
            panStartVerticalOffset = MapScrollViewer.VerticalOffset;
            MapScrollViewer.CaptureMouse();
            e.Handled = true;
        }

        private bool IsMapNode(DependencyObject source)
        {
            while (source != null)
            {
                if (source is Button button && button.Tag != null)
                    return true;

                if (source is Canvas canvas && ReferenceEquals(canvas, MapCanvas))
                    break;

                source = VisualTreeHelper.GetParent(source);
            }

            return false;
        }

        private void MapScrollViewer_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isPanning)
                return;

            Point current = e.GetPosition(MapScrollViewer);
            double deltaX = panStartPoint.X - current.X;
            double deltaY = panStartPoint.Y - current.Y;

            double newH = panStartHorizontalOffset + deltaX;
            double newV = panStartVerticalOffset + deltaY;

            double maxH = Math.Max(0, MapScrollViewer.ExtentWidth - MapScrollViewer.ViewportWidth);
            double maxV = Math.Max(0, MapScrollViewer.ExtentHeight - MapScrollViewer.ViewportHeight);

            MapScrollViewer.ScrollToHorizontalOffset(Math.Max(0, Math.Min(newH, maxH)));
            MapScrollViewer.ScrollToVerticalOffset(Math.Max(0, Math.Min(newV, maxV)));
        }

        private void MapScrollViewer_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!isPanning)
                return;

            isPanning = false;
            MapScrollViewer.ReleaseMouseCapture();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchBox.Text))
                return;

            string queryLower = SearchBox.Text.Trim().ToLower();

            Topic target = null;
            foreach (Topic topic in mapTopics)
            {
                if (NodeMatches(topic, queryLower))
                {
                    target = topic;
                    break;
                }
            }

            if (target != null)
                CenterOnNode(target);
        }

        private static bool ContainsIgnoreCase(string value, string queryLower)
        {
            return !string.IsNullOrWhiteSpace(value) && value.ToLower().Contains(queryLower);
        }

        private bool NodeMatches(Topic topic, string queryLower)
        {
            if (topic == null)
                return false;

            return ContainsIgnoreCase(topic.TitleUk, queryLower)
                   || ContainsIgnoreCase(topic.TitleEn, queryLower)
                   || ContainsIgnoreCase(topic.DescriptionUk, queryLower)
                   || ContainsIgnoreCase(topic.DescriptionEn, queryLower);
        }

        private void CenterOnNode(Topic topic)
        {
            if (!nodeRects.TryGetValue(topic, out Rect rect))
                return;

            CenterOnPoint(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
        }

        private void CenterOnPoint(double centerX, double centerY)
        {
            MapScrollViewer.UpdateLayout();

            if (MapScrollViewer.ViewportWidth <= 1 || MapScrollViewer.ViewportHeight <= 1)
                return;

            double offsetX = centerX * mapZoom - MapScrollViewer.ViewportWidth / 2;
            double offsetY = centerY * mapZoom - MapScrollViewer.ViewportHeight / 2;

            double maxOffsetX = Math.Max(0, MapScrollViewer.ExtentWidth - MapScrollViewer.ViewportWidth);
            double maxOffsetY = Math.Max(0, MapScrollViewer.ExtentHeight - MapScrollViewer.ViewportHeight);

            offsetX = Math.Max(0, Math.Min(offsetX, maxOffsetX));
            offsetY = Math.Max(0, Math.Min(offsetY, maxOffsetY));

            MapScrollViewer.ScrollToHorizontalOffset(offsetX);
            MapScrollViewer.ScrollToVerticalOffset(offsetY);
        }

        private void AddLine(double x1, double y1, double x2, double y2)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = Brushes.White,
                StrokeThickness = 2.5
            };

            MapCanvas.Children.Insert(0, line);

            IncludeInMapBounds(x1, y1, 0, 0);
            IncludeInMapBounds(x2, y2, 0, 0);
        }

        private static ImageSource LoadMapImage(string fileName)
        {
            string path = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Resources",
                "Map",
                fileName);

            if (!File.Exists(path))
                return null;

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();

            return RemoveBlackBackground(image);
        }

        private static ImageSource RemoveBlackBackground(BitmapSource source)
        {
            var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i];
                byte g = pixels[i + 1];
                byte r = pixels[i + 2];

                if (r <= 15 && g <= 15 && b <= 15)
                    pixels[i + 3] = 0;
            }

            var transparent = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            transparent.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
            transparent.Freeze();
            return transparent;
        }

        private static ImageSource GetTopicPendingImage()
        {
            if (topicPendingImage == null)
                topicPendingImage = LoadMapImage("topic_pending.png");

            return topicPendingImage;
        }

        private static ImageSource GetTopicCompletedImage()
        {
            if (topicCompletedImage == null)
                topicCompletedImage = LoadMapImage("topic_completed.png");

            return topicCompletedImage;
        }

        private static ImageSource GetSubtopicPendingImage()
        {
            if (subtopicPendingImage == null)
                subtopicPendingImage = LoadMapImage("subtopic_pending.png");

            return subtopicPendingImage;
        }

        private static ImageSource GetSubtopicCompletedImage()
        {
            if (subtopicCompletedImage == null)
                subtopicCompletedImage = LoadMapImage("subtopic_completed.png");

            return subtopicCompletedImage;
        }

        private static ImageSource GetMapRootImage()
        {
            if (mapRootImage == null)
                mapRootImage = LoadMapImage("map_root.png");

            return mapRootImage;
        }

        private static ImageSource GetNodeIcon(bool isMainTopic, bool completed)
        {
            if (isMainTopic)
                return completed ? GetTopicCompletedImage() : GetTopicPendingImage();

            return completed ? GetSubtopicCompletedImage() : GetSubtopicPendingImage();
        }

        private string GetTopicKey(Topic topic)
        {
            if (topic == null)
                return "";

            if (!string.IsNullOrWhiteSpace(topic.TitleUk))
                return topic.TitleUk;

            return topic.Title;
        }

        private void CompleteTopic_Click(object sender, RoutedEventArgs e)
        {
            if (vm.SelectedTopic == null)
            {
                LocalizedMessages.Show("MsgSelectTopicFirst");
                return;
            }

            string key = GetTopicKey(vm.SelectedTopic);

            if (!completedTopics.Contains(key))
                completedTopics.Add(key);

            ProgressService.Save(App.CurrentUser, completedTopics);

            BuildMap(centerOnMap: false);
            UpdateProgress();
        }

        private void UpdateProgress()
        {
            if (mapTopics.Count == 0)
            {
                UserProgressBar.Value = 0;
                ProgressText.Text = FormatProgressPercent(0);
                return;
            }

            int completedCount = 0;

            foreach (Topic topic in mapTopics)
            {
                if (completedTopics.Contains(GetTopicKey(topic)))
                    completedCount++;
            }

            double percent = completedCount * 100.0 / mapTopics.Count;

            UserProgressBar.Value = percent;
            ProgressText.Text = FormatProgressPercent((int)percent);
        }

        private static string FormatProgressPercent(int percent)
        {
            string format = Application.Current.TryFindResource("ProgressPercent") as string;

            if (string.IsNullOrEmpty(format))
                return string.Format("Progress: {0}%", percent);

            try
            {
                return string.Format(format, percent);
            }
            catch (FormatException)
            {
                return string.Format("Progress: {0}%", percent);
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!App.CurrentUser.IsAdmin)
            {
                LocalizedMessages.Show("MsgAdminAddTopicsOnly");
                return;
            }

            if (string.IsNullOrWhiteSpace(NewTopicBox.Text))
            {
                LocalizedMessages.Show("MsgEnterTopicTitle");
                return;
            }

            vm.AddTopic(NewTopicBox.Text);
            NewTopicBox.Text = "";

            BuildMap(centerOnMap: false);
            UpdateProgress();
        }

        private void AddSubtopic_Click(object sender, RoutedEventArgs e)
        {
            if (!App.CurrentUser.IsAdmin)
            {
                LocalizedMessages.Show("MsgAdminAddSubtopicsOnly");
                return;
            }

            if (vm.SelectedTopic == null)
            {
                LocalizedMessages.Show("MsgSelectTopicFirst");
                return;
            }

            if (string.IsNullOrWhiteSpace(NewSubtopicBox.Text))
            {
                LocalizedMessages.Show("MsgEnterSubtopicTitle");
                return;
            }

            if (vm.IsRootTopic(vm.SelectedTopic))
            {
                LocalizedMessages.Show("MsgCannotAddSubtopicToRoot");
                return;
            }

            vm.AddSubtopic(vm.SelectedTopic, NewSubtopicBox.Text);
            NewSubtopicBox.Text = "";

            BuildMap(centerOnMap: false);
            UpdateProgress();
        }

        private void SaveEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!App.CurrentUser.IsAdmin)
            {
                LocalizedMessages.Show("MsgAdminEditOnly");
                return;
            }

            if (vm.SelectedTopic == null)
            {
                LocalizedMessages.Show("MsgSelectTopicFirst");
                return;
            }

            vm.SaveEdit();

            BuildMap(centerOnMap: false);
            UpdateProgress();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!App.CurrentUser.IsAdmin)
            {
                LocalizedMessages.Show("MsgAdminDeleteOnly");
                return;
            }

            if (vm.SelectedTopic == null)
            {
                LocalizedMessages.Show("MsgSelectTopicFirst");
                return;
            }

            if (vm.IsRootTopic(vm.SelectedTopic))
            {
                LocalizedMessages.Show("MsgCannotDeleteRoot");
                return;
            }

            vm.DeleteTopic(vm.SelectedTopic);

            BuildMap(centerOnMap: false);
            UpdateProgress();
        }
    }
}
