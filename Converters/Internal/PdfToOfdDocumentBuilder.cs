using System;
using System.IO;
using System.Linq;
using XiaoFeng.Ofd.BasicStructure;
using XiaoFeng.Ofd.BaseType;
using XiaoFeng.Ofd.Internal;
using UglyToad.PdfPig;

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
    /// PDF 转 OFD 文档构建器
    /// </summary>
    internal class PdfToOfdDocumentBuilder
    {
        #region 构造器
        /// <summary>
        /// 初始化一个新实例
        /// </summary>
        /// <param name="options">配置项</param>
        /// <param name="result">转换结果</param>
        public PdfToOfdDocumentBuilder(PdfToOfdOptions options, PdfToOfdResult result)
        {
            this.Options = options;
            this.Result = result;
        }
        #endregion

        #region 属性
        /// <summary>
        /// 配置项
        /// </summary>
        private PdfToOfdOptions Options { get; }
        /// <summary>
        /// 转换结果
        /// </summary>
        private PdfToOfdResult Result { get; }
        #endregion

        #region 方法
        /// <summary>
        /// 构建 OFD 文档
        /// </summary>
        /// <param name="pdfStream">PDF 流</param>
        /// <param name="title">文档标题</param>
        /// <returns>OFD 文档</returns>
        public OFDDocument Build(Stream pdfStream, string title)
        {
            var ofdDocument = this.CreateDocument(title);
            using (var pdfDocument = PdfDocument.Open(pdfStream))
            {
                var structure = ofdDocument.Documents.First();
                var fontRegistry = new PdfFontRegistry(structure.Document, structure.PublicRes, this.Options, this.Result);
                var pageMapper = new PdfPageMapper(structure, fontRegistry, this.Result);
                foreach (var pdfPage in pdfDocument.GetPages())
                {
                    var width = PdfCoordinateHelper.ToMillimeter(pdfPage.Width);
                    var height = PdfCoordinateHelper.ToMillimeter(pdfPage.Height);
                    if (structure.Document.CommonData.First().PageArea == null)
                    {
                        structure.Document.CommonData.First().PageArea = new PageArea
                        {
                            PhysicalBox = new Box(0, 0, width, height)
                        };
                    }

                    var ofdPage = new BasicStructure.Page
                    {
                        Area = new PageArea
                        {
                            PhysicalBox = new Box(0, 0, width, height)
                        }
                    };
                    pageMapper.MapPage(pdfPage, ofdPage);
                    structure.AddPage(ofdPage);
                    this.Result.PageCount++;
                }
            }
            return ofdDocument;
        }

        /// <summary>
        /// 创建 OFD 文档骨架
        /// </summary>
        /// <param name="title">标题</param>
        /// <returns>OFD 文档</returns>
        private OFDDocument CreateDocument(string title)
        {
            var ofdDocument = new OFDDocument();
            ofdDocument.DocumentInfo.Title = title.IsNullOrWhiteSpace() ? "未命名文档" : title;
            var structure = new DocumentStructure();
            var commonData = new CommonData
            {
                MaxUnitID = 0
            };
            structure.Document.AddCommonData(commonData);
            ofdDocument.Documents.Add(structure);
            return ofdDocument;
        }
        #endregion
    }
}
