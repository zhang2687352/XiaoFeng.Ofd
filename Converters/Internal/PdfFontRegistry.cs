using System;
using System.Collections.Generic;
using System.Linq;
using XiaoFeng.Ofd.BasicStructure;
using XiaoFeng.Ofd.Fonts;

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
    /// PDF 字体注册器
    /// </summary>
    internal class PdfFontRegistry
    {
        #region 构造器
        /// <summary>
        /// 初始化一个新实例
        /// </summary>
        /// <param name="document">OFD 文档</param>
        /// <param name="publicRes">公共资源</param>
        /// <param name="options">配置项</param>
        /// <param name="result">转换结果</param>
        public PdfFontRegistry(Document document, PublicRes publicRes, PdfToOfdOptions options, PdfToOfdResult result)
        {
            this.Document = document;
            this.PublicRes = publicRes;
            this.Options = options;
            this.Result = result;
        }
        #endregion

        #region 属性
        /// <summary>
        /// 文档
        /// </summary>
        private Document Document { get; }
        /// <summary>
        /// 公共资源
        /// </summary>
        private PublicRes PublicRes { get; }
        /// <summary>
        /// 配置项
        /// </summary>
        private PdfToOfdOptions Options { get; }
        /// <summary>
        /// 结果
        /// </summary>
        private PdfToOfdResult Result { get; }
        /// <summary>
        /// 已注册字体
        /// </summary>
        private Dictionary<string, Font> Fonts { get; } = new Dictionary<string, Font>(StringComparer.OrdinalIgnoreCase);
        #endregion

        #region 方法
        /// <summary>
        /// 解析字体
        /// </summary>
        /// <param name="pdfFontName">PDF 字体名称</param>
        /// <returns>OFD 字体</returns>
        public Font Resolve(string pdfFontName)
        {
            var normalizedName = this.NormalizeFontName(pdfFontName);
            if (this.Fonts.TryGetValue(normalizedName, out var font)) return font;

            font = this.CreateFont(normalizedName, pdfFontName);
            this.PublicRes.AddFont(font);
            this.Fonts[normalizedName] = font;
            return font;
        }

        /// <summary>
        /// 规范化字体名称
        /// </summary>
        /// <param name="pdfFontName">PDF 字体名称</param>
        /// <returns>规范化结果</returns>
        private string NormalizeFontName(string pdfFontName)
        {
            if (pdfFontName.IsNullOrWhiteSpace()) return this.Options.DefaultFontName;
            var value = pdfFontName.Trim();
            var index = value.IndexOf('+');
            if (index > -1 && index < value.Length - 1)
                value = value.Substring(index + 1);
            return value.Replace(" ", string.Empty);
        }

        /// <summary>
        /// 创建字体
        /// </summary>
        /// <param name="normalizedName">规范化名称</param>
        /// <param name="originalName">原始名称</param>
        /// <returns>字体</returns>
        private Font CreateFont(string normalizedName, string originalName)
        {
            var fontId = this.Document.GetMaxUnitIDAndAdd();
            if (normalizedName.IndexOf("SimSun", StringComparison.OrdinalIgnoreCase) > -1 || normalizedName.Contains("宋体"))
                return Font.SimSun((uint)fontId);
            if (normalizedName.IndexOf("SimHei", StringComparison.OrdinalIgnoreCase) > -1 || normalizedName.Contains("黑体"))
                return Font.SimHei((uint)fontId);
            if (normalizedName.IndexOf("MicrosoftYaHei", StringComparison.OrdinalIgnoreCase) > -1 || normalizedName.Contains("微软雅黑") || normalizedName.IndexOf("MSYH", StringComparison.OrdinalIgnoreCase) > -1)
                return Font.MicrosoftYahei((uint)fontId);
            if (normalizedName.IndexOf("FangSong", StringComparison.OrdinalIgnoreCase) > -1 || normalizedName.Contains("仿宋"))
                return Font.FangSong((uint)fontId);

            var fallbackName = this.Options.DefaultFontName;
            this.Result?.Warnings?.Add($"未识别 PDF 字体 '{originalName ?? "<null>"}'，已回退为 '{fallbackName}'.");
            return new Font(fontId, fallbackName, fallbackName);
        }
        #endregion
    }
}
