using System.Windows;
using System.Windows.Controls;

namespace OutboundFileTransferTool.Components
{
    /// <summary>
    /// 모던 스타일의 ProgressBar
    /// </summary>
    public class ModernProgressBar : ProgressBar
    {
        static ModernProgressBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ModernProgressBar),
                new FrameworkPropertyMetadata(typeof(ModernProgressBar)));
        }

        // ProgressBar 타입 (기본, 애니메이션, 성공)
        public static readonly DependencyProperty ProgressBarTypeProperty =
            DependencyProperty.Register(
                nameof(ProgressBarType),
                typeof(ProgressBarType),
                typeof(ModernProgressBar),
                new PropertyMetadata(ProgressBarType.Default));

        public ProgressBarType ProgressBarType
        {
            get => (ProgressBarType)GetValue(ProgressBarTypeProperty);
            set => SetValue(ProgressBarTypeProperty, value);
        }
    }

    /// <summary>
    /// ProgressBar 타입 열거형
    /// </summary>
    public enum ProgressBarType
    {
        /// <summary>기본 스타일</summary>
        Default,
        /// <summary>그라데이션 애니메이션 스타일</summary>
        Animated,
        /// <summary>성공 (녹색) 스타일</summary>
        Success
    }
}