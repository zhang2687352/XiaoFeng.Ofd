using System;
using System.IO;
using XiaoFeng.Ofd.Converters.Internal;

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
namespace XiaoFeng.Ofd.Converters
{
    /// <summary>
    /// PDF 转 OFD 转换器
    /// </summary>
    public class PdfToOfdConverter
    {
        #region 构造器
        /// <summary>
        /// 初始化一个新实例
        /// </summary>
        public PdfToOfdConverter() : this(new PdfToOfdOptions())
        {
        }
        /// <summary>
        /// 初始化一个新实例
        /// </summary>
        /// <param name="options">配置项</param>
        public PdfToOfdConverter(PdfToOfdOptions options)
        {
            this.Options = options ?? new PdfToOfdOptions();
        }
        #endregion

        #region 属性
        /// <summary>
        /// 配置项
        /// </summary>
        public PdfToOfdOptions Options { get; }
        #endregion

        #region 方法
        /// <summary>
        /// 转换 PDF 文件到 OFD 文件
        /// </summary>
        /// <param name="pdfPath">PDF 文件路径</param>
        /// <param name="ofdPath">OFD 文件路径</param>
        /// <returns>转换结果</returns>
        public PdfToOfdResult Convert(string pdfPath, string ofdPath)
        {
            var result = new PdfToOfdResult();
            if (pdfPath.IsNullOrEmpty())
            {
                result.Errors.Add("PDF 文件路径不能为空.");
                return result;
            }
            if (!File.Exists(pdfPath))
            {
                result.Errors.Add($"PDF 文件不存在: {pdfPath}");
                return result;
            }
            if (ofdPath.IsNullOrEmpty())
            {
                result.Errors.Add("OFD 文件路径不能为空.");
                return result;
            }
            try
            {
                using (var pdfStream = File.Open(pdfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    return this.ConvertInternal(pdfStream, ofdPath, Path.GetFileNameWithoutExtension(pdfPath));
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
                return result;
            }
        }
        /// <summary>
        /// 转换 PDF 流到 OFD 流
        /// </summary>
        /// <param name="pdfStream">PDF 流</param>
        /// <param name="ofdStream">OFD 流</param>
        /// <returns>转换结果</returns>
        public PdfToOfdResult Convert(Stream pdfStream, Stream ofdStream)
        {
            var result = new PdfToOfdResult();
            if (pdfStream == null)
            {
                result.Errors.Add("PDF 流不能为空.");
                return result;
            }
            if (ofdStream == null)
            {
                result.Errors.Add("OFD 流不能为空.");
                return result;
            }
            try
            {
                var tempPath = Path.Combine(Path.GetTempPath(), $"pdf-to-ofd-{Guid.NewGuid():N}.ofd");
                var convertResult = this.ConvertInternal(pdfStream, tempPath, "未命名文档");
                if (!convertResult.Success) return convertResult;

                using (var fileStream = File.OpenRead(tempPath))
                {
                    fileStream.CopyTo(ofdStream);
                }
                File.Delete(tempPath);
                return convertResult;
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
                return result;
            }
        }

        /// <summary>
        /// 内部转换流程
        /// </summary>
        /// <param name="pdfStream">PDF 流</param>
        /// <param name="ofdPath">OFD 路径</param>
        /// <param name="title">标题</param>
        /// <returns>转换结果</returns>
        private PdfToOfdResult ConvertInternal(Stream pdfStream, string ofdPath, string title)
        {
            var result = new PdfToOfdResult();
            var builder = new PdfToOfdDocumentBuilder(this.Options, result);
            using (var ofdDocument = builder.Build(pdfStream, title))
            {
                if (File.Exists(ofdPath)) File.Delete(ofdPath);
                if (!ofdDocument.Save(ofdPath))
                {
                    if (ofdDocument.ErrorMessage != null && ofdDocument.ErrorMessage.Count > 0)
                        result.Errors.AddRange(ofdDocument.ErrorMessage);
                    if (result.Errors.Count == 0)
                        result.Errors.Add("OFD 文档保存失败.");
                    return result;
                }
            }

            result.Success = !File.Exists(ofdPath) ? false : result.Errors.Count == 0;
            if (!result.Success && result.Errors.Count == 0)
                result.Errors.Add("OFD 文件生成失败.");
            return result;
        }
        #endregion
    }
}
