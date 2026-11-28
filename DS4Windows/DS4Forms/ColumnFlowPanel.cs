/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System;
using System.Windows;
using System.Windows.Controls;

namespace DS4WinWPF.DS4Forms
{
    /// <summary>
    /// Lays out children as whole blocks in equal width columns. The number of
    /// columns follows the available width, and each child goes, in order, to
    /// the shortest column. A block is never split across columns.
    /// </summary>
    public class ColumnFlowPanel : Panel
    {
        public static readonly DependencyProperty MinColumnWidthProperty =
            DependencyProperty.Register(nameof(MinColumnWidth), typeof(double), typeof(ColumnFlowPanel),
                new FrameworkPropertyMetadata(360.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty MaxColumnsProperty =
            DependencyProperty.Register(nameof(MaxColumns), typeof(int), typeof(ColumnFlowPanel),
                new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty SpacingProperty =
            DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(ColumnFlowPanel),
                new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public double MinColumnWidth
        {
            get => (double)GetValue(MinColumnWidthProperty);
            set => SetValue(MinColumnWidthProperty, value);
        }

        public int MaxColumns
        {
            get => (int)GetValue(MaxColumnsProperty);
            set => SetValue(MaxColumnsProperty, value);
        }

        public double Spacing
        {
            get => (double)GetValue(SpacingProperty);
            set => SetValue(SpacingProperty, value);
        }

        private int ColumnCount(double width)
        {
            if (double.IsInfinity(width) || double.IsNaN(width))
            {
                return Math.Max(1, MaxColumns);
            }

            int count = (int)Math.Floor((width + Spacing) / (MinColumnWidth + Spacing));
            return Math.Clamp(count, 1, Math.Max(1, MaxColumns));
        }

        private double ColumnWidth(double width, int columns)
        {
            if (double.IsInfinity(width) || double.IsNaN(width))
            {
                return MinColumnWidth;
            }

            return Math.Max(0, (width - Spacing * (columns - 1)) / columns);
        }

        /// <summary>
        /// Place children and return their rectangles. Shared by measure and arrange
        /// so both passes agree.
        /// </summary>
        private Rect[] Layout(double width, bool measure, out Size total)
        {
            int columns = ColumnCount(width);
            double columnWidth = ColumnWidth(width, columns);
            double[] heights = new double[columns];
            Rect[] rects = new Rect[InternalChildren.Count];

            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (measure)
                {
                    child.Measure(new Size(columnWidth, double.PositiveInfinity));
                }

                if (child.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                int target = 0;
                for (int c = 1; c < columns; c++)
                {
                    if (heights[c] < heights[target])
                    {
                        target = c;
                    }
                }

                double top = heights[target] > 0 ? heights[target] + Spacing : 0;
                double height = child.DesiredSize.Height;
                rects[i] = new Rect(target * (columnWidth + Spacing), top, columnWidth, height);
                heights[target] = top + height;
            }

            double maxHeight = 0;
            foreach (double h in heights)
            {
                maxHeight = Math.Max(maxHeight, h);
            }

            total = new Size(columns * columnWidth + Spacing * (columns - 1), maxHeight);
            return rects;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            Layout(availableSize.Width, true, out Size total);
            return total;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            // Measure again in case the final width differs from the measured one.
            // WPF skips the work when the constraint did not change.
            Rect[] rects = Layout(finalSize.Width, true, out _);
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                InternalChildren[i].Arrange(rects[i]);
            }

            return finalSize;
        }
    }
}
