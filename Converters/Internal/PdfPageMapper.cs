using System;
using System.Collections.Generic;
using System.Linq;
using XiaoFeng.Ofd.BasicStructure;
using XiaoFeng.Ofd.BaseType;
using XiaoFeng.Ofd.Enum;
using XiaoFeng.Ofd.Fonts;
using XiaoFeng.Ofd.Graph;
using XiaoFeng.Ofd.Images;
using XiaoFeng.Ofd.Internal;
using XiaoFeng.Ofd.PageDescription;
using PdfPage = UglyToad.PdfPig.Content.Page;

/****************************************************************
*  Copyright © (2024) www.eelf.cn All Rights Reserved.          *
*  Author : jacky                                               *
*  QQ : 7092734                                                 *
*  Email : jacky@eelf.cn                                        *
*  Site : www.eelf.cn                                           *
*  Create Time : 2026-05-15 18:24:00                            *
*  Version : v 1.0.0                                            *
*  CLR Version : 4.0.30319.42000                                *
*****************************************************************/
namespace XiaoFeng.Ofd.Converters.Internal
{
    /// <summary>
    /// PDF 页面映射器
    /// </summary>
    internal class PdfPageMapper
    {
        #region 构造器
        /// <summary>
        /// 初始化一个新实例
        /// </summary>
        /// <param name="structure">文档结构</param>
        /// <param name="fontRegistry">字体注册器</param>
        /// <param name="result">转换结果</param>
        public PdfPageMapper(DocumentStructure structure, PdfFontRegistry fontRegistry, PdfToOfdResult result)
        {
            this.Structure = structure;
            this.FontRegistry = fontRegistry;
            this.Result = result;
        }
        #endregion

        #region 属性
        /// <summary>
        /// 文档结构
        /// </summary>
        private DocumentStructure Structure { get; }
        /// <summary>
        /// 字体注册器
        /// </summary>
        private PdfFontRegistry FontRegistry { get; }
        /// <summary>
        /// 转换结果
        /// </summary>
        private PdfToOfdResult Result { get; }
        #endregion

        #region 方法
        /// <summary>
        /// 映射页面
        /// </summary>
        /// <param name="pdfPage">PDF 页面</param>
        /// <param name="ofdPage">OFD 页面</param>
        public void MapPage(PdfPage pdfPage, BasicStructure.Page ofdPage)
        {
            var layer = new Layer
            {
                ID = this.Structure.Document.GetMaxUnitIDAndAdd(),
                Type = LayerType.Body
            };

            this.MapLetters(pdfPage, layer);
            this.MapImages(pdfPage, layer);
            this.MapOperations(pdfPage, layer);

            if (layer.PageBlock != null && layer.PageBlock.Count > 0)
                ofdPage.AddLayer(layer);
        }

        /// <summary>
        /// 映射文字
        /// </summary>
        /// <param name="pdfPage">PDF 页面</param>
        /// <param name="layer">图层</param>
        private void MapLetters(PdfPage pdfPage, Layer layer)
        {
            foreach (var letter in pdfPage.Letters)
            {
                var text = letter.Value;
                if (text.IsNullOrWhiteSpace()) continue;

                var glyph = letter.BoundingBox;
                var boundary = PdfCoordinateHelper.ToBox(glyph.Left, glyph.Bottom, glyph.Right, glyph.Top, pdfPage.Height);
                if (boundary.IsEmpty) continue;

                var origin = PdfCoordinateHelper.ToPosition(letter.Location.X, letter.Location.Y, pdfPage.Height);
                var font = this.FontRegistry.Resolve(letter.FontName);
                var textObject = new TextObject
                {
                    ID = this.Structure.Document.GetMaxUnitIDAndAdd(),
                    Boundary = boundary,
                    FontID = font.ID,
                    Size = Math.Max(1F, boundary.Height),
                    FillColor = new Color(0, 0, 0)
                };

                textObject.AddText(new TextCode(text, origin.X - boundary.Left, origin.Y - boundary.Top));
                layer.AddPageBlock(textObject);
                this.Result.TextObjectCount++;
            }
        }

        /// <summary>
        /// 映射图像
        /// </summary>
        /// <param name="pdfPage">PDF 页面</param>
        /// <param name="layer">图层</param>
        private void MapImages(PdfPage pdfPage, Layer layer)
        {
            var imageIndex = 0;
            foreach (var image in pdfPage.GetImages())
            {
                if (!image.TryGetPng(out var bytes) || bytes == null || bytes.Length == 0)
                {
                    this.Result.Warnings.Add($"第 {pdfPage.Number} 页存在无法导出的图片对象，已跳过.");
                    continue;
                }

                var mediaId = this.Structure.Document.GetMaxUnitIDAndAdd();
                var media = new MultiMedia
                {
                    ID = mediaId,
                    Type = MultiMediaType.Image,
                    Format = "PNG",
                    MediaFile = $"Image_{pdfPage.Number}_{imageIndex}.png",
                    Bytes = bytes
                };
                this.Structure.DocumentRes.AddMultiMedia(media);

                var bounds = image.BoundingBox;
                var imageObject = new ImageObject
                {
                    ID = this.Structure.Document.GetMaxUnitIDAndAdd(),
                    Boundary = PdfCoordinateHelper.ToBox(bounds.Left, bounds.Bottom, bounds.Right, bounds.Top, pdfPage.Height),
                    ResourceID = mediaId
                };
                layer.AddPageBlock(imageObject);
                this.Result.ImageObjectCount++;
                imageIndex++;
            }
        }

        /// <summary>
        /// 记录暂不支持的复杂图形
        /// </summary>
        /// <param name="pdfPage">PDF 页面</param>
        /// <param name="layer">图层</param>
        private void MapOperations(PdfPage pdfPage, Layer layer)
        {
            if (pdfPage.Operations == null || pdfPage.Operations.Count == 0) return;
            var states = new Stack<PathGraphicsState>();
            var state = new PathGraphicsState();
            var commands = new List<string>();
            var points = new List<Position>();
            var unsupportedPathOperations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var operation in pdfPage.Operations)
            {
                var name = operation?.GetType().Name;
                if (name.IsNullOrWhiteSpace()) continue;

                switch (name)
                {
                    case "Push":
                        states.Push(state.Clone());
                        break;
                    case "Pop":
                        if (states.Count > 0)
                            state = states.Pop();
                        break;
                    case "ModifyCurrentTransformationMatrix":
                        state.Transform = this.MultiplyTransform(state.Transform, this.GetDoubleArray(operation, "Value"));
                        break;
                    case "SetLineWidth":
                        state.LineWidth = this.GetDoubleValue(operation, "Width");
                        break;
                    case "SetStrokeColorDeviceRgb":
                        state.StrokeColor = this.CreateColor(
                            this.GetDoubleValue(operation, "R"),
                            this.GetDoubleValue(operation, "G"),
                            this.GetDoubleValue(operation, "B"));
                        break;
                    case "BeginNewSubpath":
                        this.AddPathPoint(commands, points, "M", this.TransformPoint(operation, state.Transform, pdfPage.Height, "X", "Y"));
                        break;
                    case "AppendStraightLineSegment":
                        this.AddPathPoint(commands, points, "L", this.TransformPoint(operation, state.Transform, pdfPage.Height, "X", "Y"));
                        break;
                    case "AppendRectangle":
                        this.AddRectangle(commands, points, operation, state.Transform, pdfPage.Height);
                        break;
                    case "StrokePath":
                        this.CreatePathObject(layer, commands, points, state, stroke: true, fill: false);
                        commands.Clear();
                        points.Clear();
                        break;
                    case "FillPathNonZeroWindingRule":
                    case "FillPathEvenOddRule":
                        this.CreatePathObject(layer, commands, points, state, stroke: false, fill: true);
                        commands.Clear();
                        points.Clear();
                        break;
                    case "CloseFillPathNonZeroWindingRule":
                    case "CloseFillPathEvenOddRule":
                    case "CloseAndStrokePath":
                    case "CloseFillStrokePathNonZeroWindingRule":
                    case "CloseFillStrokePathEvenOddRule":
                        commands.Add("C");
                        this.CreatePathObject(layer, commands, points, state,
                            stroke: name.IndexOf("Stroke", StringComparison.OrdinalIgnoreCase) > -1,
                            fill: name.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) > -1);
                        commands.Clear();
                        points.Clear();
                        break;
                    case "EndPath":
                        commands.Clear();
                        points.Clear();
                        break;
                    default:
                        if (name.IndexOf("Curve", StringComparison.OrdinalIgnoreCase) > -1 ||
                            name.IndexOf("Bezier", StringComparison.OrdinalIgnoreCase) > -1)
                        {
                            unsupportedPathOperations.Add(name);
                        }
                        break;
                }
            }

            if (unsupportedPathOperations.Count > 0)
            {
                this.Result.Warnings.Add($"第 {pdfPage.Number} 页存在暂未映射的图形操作: {unsupportedPathOperations.Join(", ")}.");
            }
        }

        /// <summary>
        /// 添加路径点
        /// </summary>
        /// <param name="commands">命令集合</param>
        /// <param name="points">点集合</param>
        /// <param name="command">命令</param>
        /// <param name="point">点</param>
        private void AddPathPoint(List<string> commands, List<Position> points, string command, Position point)
        {
            commands.Add($"{command} {point.X} {point.Y}");
            points.Add(point);
        }

        /// <summary>
        /// 添加矩形
        /// </summary>
        /// <param name="commands">命令集合</param>
        /// <param name="points">点集合</param>
        /// <param name="operation">操作对象</param>
        /// <param name="transform">变换矩阵</param>
        /// <param name="pageHeight">页面高度</param>
        private void AddRectangle(List<string> commands, List<Position> points, object operation, double[] transform, double pageHeight)
        {
            var left = this.GetDoubleValue(operation, "LowerLeftX");
            var bottom = this.GetDoubleValue(operation, "LowerLeftY");
            var width = this.GetDoubleValue(operation, "Width");
            var height = this.GetDoubleValue(operation, "Height");

            var p1 = this.TransformPoint(left, bottom, transform, pageHeight);
            var p2 = this.TransformPoint(left + width, bottom, transform, pageHeight);
            var p3 = this.TransformPoint(left + width, bottom + height, transform, pageHeight);
            var p4 = this.TransformPoint(left, bottom + height, transform, pageHeight);
            this.AddPathPoint(commands, points, "M", p1);
            this.AddPathPoint(commands, points, "L", p2);
            this.AddPathPoint(commands, points, "L", p3);
            this.AddPathPoint(commands, points, "L", p4);
            commands.Add("C");
        }

        /// <summary>
        /// 创建路径对象
        /// </summary>
        /// <param name="layer">图层</param>
        /// <param name="commands">命令集合</param>
        /// <param name="points">点集合</param>
        /// <param name="state">图形状态</param>
        /// <param name="stroke">是否描边</param>
        /// <param name="fill">是否填充</param>
        private void CreatePathObject(Layer layer, List<string> commands, List<Position> points, PathGraphicsState state, bool stroke, bool fill)
        {
            if (commands == null || commands.Count == 0 || points == null || points.Count == 0) return;
            var lineWidth = Math.Max(0.1F, PdfCoordinateHelper.ToMillimeter(state.LineWidth <= 0 ? 0.1D : state.LineWidth));
            var minX = points.Min(a => a.X) - lineWidth;
            var minY = points.Min(a => a.Y) - lineWidth;
            var maxX = points.Max(a => a.X) + lineWidth;
            var maxY = points.Max(a => a.Y) + lineWidth;
            var boundary = new Box(minX, minY, Math.Max(lineWidth, maxX - minX), Math.Max(lineWidth, maxY - minY));

            var pathObject = new PathObject
            {
                ID = this.Structure.Document.GetMaxUnitIDAndAdd(),
                Boundary = boundary,
                LineWidth = lineWidth,
                Stroke = stroke,
                Fill = fill,
                StrokeColor = state.StrokeColor ?? new Color(0, 0, 0),
                FillColor = fill ? (state.StrokeColor ?? new Color(0, 0, 0)) : null,
                AbbreviatedData = this.NormalizeAbbreviatedData(commands, boundary)
            };
            layer.AddPageBlock(pathObject);
            this.Result.PathObjectCount++;
        }

        /// <summary>
        /// 归一化路径命令到对象坐标系
        /// </summary>
        /// <param name="commands">原始命令</param>
        /// <param name="boundary">对象边界</param>
        /// <returns>归一化后的命令</returns>
        private string NormalizeAbbreviatedData(List<string> commands, Box boundary)
        {
            var normalized = new List<string>();
            foreach (var command in commands)
            {
                if (command == "C")
                {
                    normalized.Add(command);
                    continue;
                }

                var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3)
                {
                    normalized.Add(command);
                    continue;
                }

                var x = parts[1].ToCast<float>() - boundary.Left;
                var y = parts[2].ToCast<float>() - boundary.Top;
                normalized.Add($"{parts[0]} {x} {y}");
            }
            return normalized.Join(" ");
        }

        /// <summary>
        /// 变换操作点
        /// </summary>
        /// <param name="operation">操作对象</param>
        /// <param name="transform">变换矩阵</param>
        /// <param name="pageHeight">页面高度</param>
        /// <param name="xProperty">X 属性名</param>
        /// <param name="yProperty">Y 属性名</param>
        /// <returns>变换后的点</returns>
        private Position TransformPoint(object operation, double[] transform, double pageHeight, string xProperty, string yProperty)
        {
            return this.TransformPoint(this.GetDoubleValue(operation, xProperty), this.GetDoubleValue(operation, yProperty), transform, pageHeight);
        }

        /// <summary>
        /// 变换点
        /// </summary>
        /// <param name="x">X 坐标</param>
        /// <param name="y">Y 坐标</param>
        /// <param name="transform">变换矩阵</param>
        /// <param name="pageHeight">页面高度</param>
        /// <returns>变换后的点</returns>
        private Position TransformPoint(double x, double y, double[] transform, double pageHeight)
        {
            if (transform == null || transform.Length < 6)
                return PdfCoordinateHelper.ToPosition(x, y, pageHeight);

            var tx = transform[0] * x + transform[2] * y + transform[4];
            var ty = transform[1] * x + transform[3] * y + transform[5];
            return PdfCoordinateHelper.ToPosition(tx, ty, pageHeight);
        }

        /// <summary>
        /// 获取 double 属性值
        /// </summary>
        /// <param name="operation">操作对象</param>
        /// <param name="propertyName">属性名称</param>
        /// <returns>数值</returns>
        private double GetDoubleValue(object operation, string propertyName)
        {
            var value = operation.GetType().GetProperty(propertyName)?.GetValue(operation, null);
            if (value == null) return 0D;
            return Convert.ToDouble(value);
        }

        /// <summary>
        /// 获取 double 数组
        /// </summary>
        /// <param name="operation">操作对象</param>
        /// <param name="propertyName">属性名称</param>
        /// <returns>数组</returns>
        private double[] GetDoubleArray(object operation, string propertyName)
        {
            var value = operation.GetType().GetProperty(propertyName)?.GetValue(operation, null);
            return value as double[];
        }

        /// <summary>
        /// 矩阵相乘
        /// </summary>
        /// <param name="left">左矩阵</param>
        /// <param name="right">右矩阵</param>
        /// <returns>结果矩阵</returns>
        private double[] MultiplyTransform(double[] left, double[] right)
        {
            if (right == null || right.Length < 6) return left;
            if (left == null || left.Length < 6) return right.ToArray();

            return new[]
            {
                left[0] * right[0] + left[2] * right[1],
                left[1] * right[0] + left[3] * right[1],
                left[0] * right[2] + left[2] * right[3],
                left[1] * right[2] + left[3] * right[3],
                left[0] * right[4] + left[2] * right[5] + left[4],
                left[1] * right[4] + left[3] * right[5] + left[5]
            };
        }

        /// <summary>
        /// 创建颜色
        /// </summary>
        /// <param name="r">红</param>
        /// <param name="g">绿</param>
        /// <param name="b">蓝</param>
        /// <returns>颜色对象</returns>
        private Color CreateColor(double r, double g, double b)
        {
            return new Color(this.ToColorComponent(r), this.ToColorComponent(g), this.ToColorComponent(b));
        }

        /// <summary>
        /// 转换颜色分量
        /// </summary>
        /// <param name="value">原始值</param>
        /// <returns>0-255 数值</returns>
        private int ToColorComponent(double value)
        {
            if (value <= 1D) value *= 255D;
            value = Math.Max(0D, Math.Min(255D, value));
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
        #endregion

        #region 类型
        /// <summary>
        /// 路径图形状态
        /// </summary>
        private class PathGraphicsState
        {
            /// <summary>
            /// 线宽
            /// </summary>
            public double LineWidth { get; set; } = 0.1D;
            /// <summary>
            /// 描边颜色
            /// </summary>
            public Color StrokeColor { get; set; } = new Color(0, 0, 0);
            /// <summary>
            /// 变换矩阵
            /// </summary>
            public double[] Transform { get; set; } = new[] { 1D, 0D, 0D, 1D, 0D, 0D };

            /// <summary>
            /// 克隆
            /// </summary>
            /// <returns>克隆结果</returns>
            public PathGraphicsState Clone()
            {
                return new PathGraphicsState
                {
                    LineWidth = this.LineWidth,
                    StrokeColor = this.StrokeColor == null ? null : new Color(this.StrokeColor.Value),
                    Transform = this.Transform?.ToArray()
                };
            }
        }
        #endregion
    }
}
