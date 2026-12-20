using System;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Xml;

namespace HostsEditor.UI
{
    public static class AppStyles
    {
        private const string StylesXaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <SolidColorBrush x:Key=""WindowBgBrush"" Color=""#F3F4F6"" />
    <SolidColorBrush x:Key=""SurfaceBrush"" Color=""#FFFFFF"" />
    <SolidColorBrush x:Key=""SubtleSurfaceBrush"" Color=""#F9FAFB"" />
    <SolidColorBrush x:Key=""BorderBrushLight"" Color=""#E2E5EA"" />
    <SolidColorBrush x:Key=""TextPrimaryBrush"" Color=""#1A1D21"" />
    <SolidColorBrush x:Key=""TextSecondaryBrush"" Color=""#5C6470"" />
    <SolidColorBrush x:Key=""AccentBrush"" Color=""#0067C0"" />
    <SolidColorBrush x:Key=""AccentHoverBrush"" Color=""#005A9E"" />
    <SolidColorBrush x:Key=""AccentPressedBrush"" Color=""#004578"" />
    <SolidColorBrush x:Key=""DangerBrush"" Color=""#C42B1C"" />
    <SolidColorBrush x:Key=""DangerBgBrush"" Color=""#FDF3F2"" />
    <SolidColorBrush x:Key=""SuccessBrush"" Color=""#0F7B0F"" />
    <SolidColorBrush x:Key=""SuccessBgBrush"" Color=""#ECF8EC"" />
    <SolidColorBrush x:Key=""WarningBrush"" Color=""#9D5D00"" />
    <SolidColorBrush x:Key=""WarningBgBrush"" Color=""#FFF4CE"" />

    <Style x:Key=""SecondaryButton"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""#FFFFFF"" />
        <Setter Property=""Foreground"" Value=""#1A1D21"" />
        <Setter Property=""BorderBrush"" Value=""#D0D5DD"" />
        <Setter Property=""BorderThickness"" Value=""1"" />
        <Setter Property=""Padding"" Value=""12,6"" />
        <Setter Property=""FontFamily"" Value=""Segoe UI"" />
        <Setter Property=""FontSize"" Value=""13"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""border""
                            Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""5""
                            Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""border"" Property=""Background"" Value=""#F3F4F6"" />
                            <Setter TargetName=""border"" Property=""BorderBrush"" Value=""#B8C0CC"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""border"" Property=""Background"" Value=""#E5E7EB"" />
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.45"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""PrimaryButton"" TargetType=""Button"" BasedOn=""{StaticResource SecondaryButton}"">
        <Setter Property=""Background"" Value=""#0067C0"" />
        <Setter Property=""Foreground"" Value=""#FFFFFF"" />
        <Setter Property=""BorderBrush"" Value=""#005A9E"" />
        <Setter Property=""FontWeight"" Value=""SemiBold"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""border""
                            Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""5""
                            Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""border"" Property=""Background"" Value=""#005A9E"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""border"" Property=""Background"" Value=""#004578"" />
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.5"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""DangerButton"" TargetType=""Button"" BasedOn=""{StaticResource SecondaryButton}"">
        <Setter Property=""Foreground"" Value=""#C42B1C"" />
        <Setter Property=""BorderBrush"" Value=""#E8B5B0"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""border""
                            Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""5""
                            Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""border"" Property=""Background"" Value=""#FDF3F2"" />
                            <Setter TargetName=""border"" Property=""BorderBrush"" Value=""#C42B1C"" />
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""border"" Property=""Background"" Value=""#F9DFDC"" />
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.45"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""ChipButton"" TargetType=""Button"" BasedOn=""{StaticResource SecondaryButton}"">
        <Setter Property=""Padding"" Value=""8,3"" />
        <Setter Property=""FontSize"" Value=""11.5"" />
        <Setter Property=""FontFamily"" Value=""Consolas"" />
    </Style>

    <Style x:Key=""ModernTextBox"" TargetType=""TextBox"">
        <Setter Property=""FontFamily"" Value=""Segoe UI"" />
        <Setter Property=""FontSize"" Value=""13"" />
        <Setter Property=""Padding"" Value=""9,6"" />
        <Setter Property=""Background"" Value=""#FFFFFF"" />
        <Setter Property=""Foreground"" Value=""#1A1D21"" />
        <Setter Property=""BorderBrush"" Value=""#C8CED8"" />
        <Setter Property=""BorderThickness"" Value=""1"" />
        <Setter Property=""VerticalContentAlignment"" Value=""Center"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""TextBox"">
                    <Border x:Name=""border""
                            Background=""{TemplateBinding Background}""
                            BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}""
                            CornerRadius=""5"">
                        <ScrollViewer x:Name=""PART_ContentHost"" Margin=""0"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""border"" Property=""BorderBrush"" Value=""#8E99A8"" />
                        </Trigger>
                        <Trigger Property=""IsKeyboardFocused"" Value=""True"">
                            <Setter TargetName=""border"" Property=""BorderBrush"" Value=""#0067C0"" />
                            <Setter TargetName=""border"" Property=""BorderThickness"" Value=""1.5"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""ModernDataGrid"" TargetType=""DataGrid"">
        <Setter Property=""Background"" Value=""#FFFFFF"" />
        <Setter Property=""Foreground"" Value=""#1A1D21"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""RowBackground"" Value=""#FFFFFF"" />
        <Setter Property=""AlternatingRowBackground"" Value=""#FAFBFD"" />
        <Setter Property=""HorizontalGridLinesBrush"" Value=""#EEF0F4"" />
        <Setter Property=""VerticalGridLinesBrush"" Value=""Transparent"" />
        <Setter Property=""GridLinesVisibility"" Value=""Horizontal"" />
        <Setter Property=""HeadersVisibility"" Value=""Column"" />
        <Setter Property=""SelectionMode"" Value=""Single"" />
        <Setter Property=""SelectionUnit"" Value=""FullRow"" />
        <Setter Property=""CanUserAddRows"" Value=""False"" />
        <Setter Property=""CanUserDeleteRows"" Value=""False"" />
        <Setter Property=""CanUserResizeRows"" Value=""False"" />
        <Setter Property=""IsReadOnly"" Value=""True"" />
        <Setter Property=""AutoGenerateColumns"" Value=""False"" />
        <Setter Property=""RowHeight"" Value=""38"" />
        <Setter Property=""FontFamily"" Value=""Segoe UI"" />
        <Setter Property=""FontSize"" Value=""13"" />
    </Style>

    <Style x:Key=""ModernColumnHeader"" TargetType=""DataGridColumnHeader"">
        <Setter Property=""Background"" Value=""#F7F8FA"" />
        <Setter Property=""Foreground"" Value=""#4B5563"" />
        <Setter Property=""FontFamily"" Value=""Segoe UI"" />
        <Setter Property=""FontWeight"" Value=""SemiBold"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""Padding"" Value=""12,10"" />
        <Setter Property=""BorderBrush"" Value=""#E2E5EA"" />
        <Setter Property=""BorderThickness"" Value=""0,0,0,1"" />
        <Setter Property=""HorizontalContentAlignment"" Value=""Left"" />
    </Style>

    <Style x:Key=""ModernDataGridRow"" TargetType=""DataGridRow"">
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Style.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter Property=""Background"" Value=""#F0F6FC"" />
            </Trigger>
            <Trigger Property=""IsSelected"" Value=""True"">
                <Setter Property=""Background"" Value=""#E1EFFB"" />
                <Setter Property=""Foreground"" Value=""#1A1D21"" />
            </Trigger>
        </Style.Triggers>
    </Style>

    <Style x:Key=""ModernDataGridCell"" TargetType=""DataGridCell"">
        <Setter Property=""BorderThickness"" Value=""0"" />
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}"" />
        <Setter Property=""VerticalAlignment"" Value=""Center"" />
        <Setter Property=""Padding"" Value=""10,0"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""DataGridCell"">
                    <Border Padding=""{TemplateBinding Padding}"" Background=""Transparent"">
                        <ContentPresenter VerticalAlignment=""Center"" />
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Style.Triggers>
            <Trigger Property=""IsSelected"" Value=""True"">
                <Setter Property=""Foreground"" Value=""#1A1D21"" />
            </Trigger>
        </Style.Triggers>
    </Style>

</ResourceDictionary>";

        public static ResourceDictionary Create()
        {
            using (StringReader sr = new StringReader(StylesXaml))
            using (XmlReader xr = XmlReader.Create(sr))
            {
                return (ResourceDictionary)XamlReader.Load(xr);
            }
        }
    }
}
