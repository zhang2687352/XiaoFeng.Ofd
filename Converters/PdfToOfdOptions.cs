using System;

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
    /// PDF 转 OFD 配置项
    /// </summary>
    public class PdfToOfdOptions
    {
        /// <summary>
        /// 默认字体名称
        /// </summary>
        public string DefaultFontName { get; set; } = "宋体";
        /// <summary>
        /// 兜底字体名称
        /// </summary>
        public string FallbackFontName { get; set; } = "黑体";
        /// <summary>
        /// 是否忽略不支持的路径对象
        /// </summary>
        public bool IgnoreUnsupportedPath { get; set; } = true;
    }
}
