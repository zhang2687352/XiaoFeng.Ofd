using System;
using XiaoFeng.Ofd.BaseType;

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
    /// PDF 坐标转换辅助类
    /// </summary>
    internal static class PdfCoordinateHelper
    {
        /// <summary>
        /// 点到毫米的转换倍率
        /// </summary>
        internal const double PointToMillimeterFactor = 25.4D / 72D;

        /// <summary>
        /// 点转毫米
        /// </summary>
        /// <param name="point">点值</param>
        /// <returns>毫米值</returns>
        public static float ToMillimeter(double point)
        {
            return (float)Math.Round(point * PointToMillimeterFactor, 4);
        }

        /// <summary>
        /// PDF 点位转换为 OFD 坐标点
        /// </summary>
        /// <param name="x">PDF X 坐标</param>
        /// <param name="y">PDF Y 坐标</param>
        /// <param name="pageHeight">PDF 页面高度</param>
        /// <returns>OFD 坐标点</returns>
        public static Position ToPosition(double x, double y, double pageHeight)
        {
            return new Position(ToMillimeter(x), ToMillimeter(pageHeight - y));
        }

        /// <summary>
        /// PDF 矩形转换为 OFD 矩形
        /// </summary>
        /// <param name="left">左边</param>
        /// <param name="bottom">下边</param>
        /// <param name="right">右边</param>
        /// <param name="top">上边</param>
        /// <param name="pageHeight">页面高度</param>
        /// <returns>OFD 矩形</returns>
        public static Box ToBox(double left, double bottom, double right, double top, double pageHeight)
        {
            var width = Math.Max(0D, right - left);
            var height = Math.Max(0D, top - bottom);
            var ofdTop = pageHeight - top;
            return new Box(ToMillimeter(left), ToMillimeter(ofdTop), ToMillimeter(width), ToMillimeter(height));
        }
    }
}
