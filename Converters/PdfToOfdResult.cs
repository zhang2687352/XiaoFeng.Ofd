using System.Collections.Generic;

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
    /// PDF 转 OFD 结果
    /// </summary>
    public class PdfToOfdResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }
        /// <summary>
        /// 页数
        /// </summary>
        public int PageCount { get; set; }
        /// <summary>
        /// 文本对象数量
        /// </summary>
        public int TextObjectCount { get; set; }
        /// <summary>
        /// 图片对象数量
        /// </summary>
        public int ImageObjectCount { get; set; }
        /// <summary>
        /// 路径对象数量
        /// </summary>
        public int PathObjectCount { get; set; }
        /// <summary>
        /// 警告信息
        /// </summary>
        public List<string> Warnings { get; set; } = new List<string>();
        /// <summary>
        /// 错误信息
        /// </summary>
        public List<string> Errors { get; set; } = new List<string>();
    }
}
