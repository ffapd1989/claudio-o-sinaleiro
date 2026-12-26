using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

public static class SettingsTheme
{
    public const string Page = "Page";
    public const string Ink = "Ink";
    public const string QuietInk = "QuietInk";
    public const string Card = "Card";
    public const string CardBorder = "CardBorder";
    public const string Divider = "Divider";
    public const string Accent = "Accent";
    public const string AccentInk = "AccentInk";
    public const string Danger = "Danger";
    public const string Skyline = "Skyline";
    public const string AccentButton = "AccentButton";
    public const string Navigation = "Navigation";

    const int ImmersiveDarkMode = 20;
    const int LightShadeOfAccent = 1;
    const int DarkShadeOfAccent = 4;
    const string AccentKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

    public const string Styles = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='FocusRing'>
    <Setter Property='Control.Template'>
      <Setter.Value>
        <ControlTemplate>
          <Rectangle Margin='-3' RadiusX='6' RadiusY='6' StrokeThickness='2' Stroke='{DynamicResource Ink}' SnapsToDevicePixels='True'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='Button'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/>
    <Setter Property='Background' Value='{DynamicResource Control}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource ControlBorder}'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='12,4,12,5'/>
    <Setter Property='MinHeight' Value='32'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border CornerRadius='4' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' SnapsToDevicePixels='True'>
            <Border x:Name='Shade' CornerRadius='3' Padding='{TemplateBinding Padding}'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
            </Border>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Shade' Property='Background' Value='{DynamicResource Hover}'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='Shade' Property='Background' Value='{DynamicResource Pressed}'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='AccentButton' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
    <Setter Property='Foreground' Value='{DynamicResource AccentInk}'/>
    <Setter Property='Background' Value='{DynamicResource Accent}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Accent}'/>
  </Style>

  <Style TargetType='Hyperlink'>
    <Setter Property='Foreground' Value='{DynamicResource Accent}'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/>
    <Setter Property='Background' Value='{DynamicResource Control}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource ControlBorder}'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='8,6'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border CornerRadius='4' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' SnapsToDevicePixels='True'>
            <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' Focusable='False'/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <StackPanel Orientation='Horizontal' Background='Transparent'>
            <Border x:Name='Box' Width='20' Height='20' CornerRadius='4' Background='{DynamicResource Control}' BorderBrush='{DynamicResource BoxBorder}' BorderThickness='1' VerticalAlignment='Center' SnapsToDevicePixels='True'>
              <Path x:Name='Mark' Data='M 4.5,10 L 8.2,13.6 L 15,6.2' Stroke='{DynamicResource AccentInk}' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
            </Border>
            <ContentPresenter x:Name='Label' Margin='8,0,0,1' VerticalAlignment='Center' RecognizesAccessKey='True'/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property='HasContent' Value='False'><Setter TargetName='Label' Property='Visibility' Value='Collapsed'/></Trigger>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Box' Property='Background' Value='{DynamicResource ControlHover}'/></Trigger>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='Box' Property='Background' Value='{DynamicResource Accent}'/>
              <Setter TargetName='Box' Property='BorderBrush' Value='{DynamicResource Accent}'/>
              <Setter TargetName='Mark' Property='Visibility' Value='Visible'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBoxItem'>
          <Border x:Name='Face' CornerRadius='4' Margin='4,1' Background='Transparent' SnapsToDevicePixels='True'>
            <Grid>
              <Border x:Name='Pill' Width='3' Height='16' CornerRadius='1.5' Background='{DynamicResource Accent}' HorizontalAlignment='Left' VerticalAlignment='Center' Visibility='Collapsed'/>
              <ContentPresenter Margin='11,6,11,7'/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Face' Property='Background' Value='{DynamicResource Hover}'/></Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='Face' Property='Background' Value='{DynamicResource Selected}'/>
              <Setter TargetName='Pill' Property='Visibility' Value='Visible'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/>
    <Setter Property='MinHeight' Value='32'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='ScrollViewer.VerticalScrollBarVisibility' Value='Auto'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border CornerRadius='4' Background='{DynamicResource Control}' BorderBrush='{DynamicResource ControlBorder}' BorderThickness='1' SnapsToDevicePixels='True'>
                    <Border x:Name='Shade' CornerRadius='3'>
                      <Path Data='M 0,0 L 4.5,4.5 L 9,0' Stroke='{DynamicResource QuietInk}' StrokeThickness='1.3' StrokeStartLineCap='Round' StrokeEndLineCap='Round' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,1,12,0'/>
                    </Border>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Shade' Property='Background' Value='{DynamicResource Hover}'/></Trigger>
                    <Trigger Property='IsChecked' Value='True'><Setter TargetName='Shade' Property='Background' Value='{DynamicResource Pressed}'/></Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter IsHitTestVisible='False' Margin='12,0,32,1' VerticalAlignment='Center' HorizontalAlignment='Left' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>
            <Popup x:Name='PART_Popup' AllowsTransparency='True' Focusable='False' Placement='Bottom' PopupAnimation='Fade' HorizontalOffset='-10' IsOpen='{TemplateBinding IsDropDownOpen}'>
              <Border Margin='10,3,10,12' MinWidth='{TemplateBinding ActualWidth}' MaxHeight='{TemplateBinding MaxDropDownHeight}' CornerRadius='7' Padding='0,3' Background='{DynamicResource Flyout}' BorderBrush='{DynamicResource FlyoutBorder}' BorderThickness='1' SnapsToDevicePixels='True'>
                <Border.Effect><DropShadowEffect BlurRadius='14' ShadowDepth='3' Direction='270' Opacity='0.28'/></Border.Effect>
                <ScrollViewer RenderOptions.ClearTypeHint='Enabled'><ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/></ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='SliderSide' TargetType='RepeatButton'>
    <Setter Property='Focusable' Value='False'/>
    <Setter Property='IsTabStop' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='RepeatButton'>
          <Border Background='Transparent'><Border Height='4' CornerRadius='2' Background='{TemplateBinding Background}' VerticalAlignment='Center'/></Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='Slider'>
    <Setter Property='MinHeight' Value='32'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Slider'>
          <Track x:Name='PART_Track' VerticalAlignment='Center'>
            <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Style='{StaticResource SliderSide}' Background='{DynamicResource Accent}'/></Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource SliderSide}' Background='{DynamicResource BoxBorder}'/></Track.IncreaseRepeatButton>
            <Track.Thumb>
              <Thumb Width='20' Height='20'>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'>
                    <Grid>
                      <Ellipse Fill='{DynamicResource Flyout}' Stroke='{DynamicResource ControlBorder}' StrokeThickness='1'/>
                      <Ellipse x:Name='Dot' Width='10' Height='10' Fill='{DynamicResource Accent}'/>
                    </Grid>
                    <ControlTemplate.Triggers>
                      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Dot' Property='Width' Value='13'/><Setter TargetName='Dot' Property='Height' Value='13'/></Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='MinWidth' Value='8'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track' IsDirectionReversed='True'>
            <Track.Thumb>
              <Thumb>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Margin='2,0' Background='{DynamicResource BoxBorder}'/></ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='NavigationItem' TargetType='ListBoxItem'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/>
    <Setter Property='FocusVisualStyle' Value='{StaticResource FocusRing}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ListBoxItem'>
          <Border x:Name='Face' CornerRadius='4' Margin='0,2' Background='Transparent' SnapsToDevicePixels='True'>
            <Grid>
              <Border x:Name='Pill' Width='3' Height='16' CornerRadius='1.5' Background='{DynamicResource Accent}' HorizontalAlignment='Left' VerticalAlignment='Center' Visibility='Collapsed'/>
              <ContentPresenter Margin='14,8,12,9'/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Face' Property='Background' Value='{DynamicResource Hover}'/></Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='Face' Property='Background' Value='{DynamicResource Selected}'/>
              <Setter TargetName='Pill' Property='Visibility' Value='Visible'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Navigation' TargetType='ListBox'>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='ItemContainerStyle' Value='{StaticResource NavigationItem}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ListBox'><ItemsPresenter/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

    public static void Apply(Window window)
    {
        window.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Styles));
        window.SetResourceReference(Control.ForegroundProperty, Ink);
        window.SetResourceReference(Control.BackgroundProperty, Page);
        Paint(window, Look.WindowsIsLight(), SystemParameters.HighContrast);
        UserPreferenceChangedEventHandler repaint = (sender, args) => window.Dispatcher.BeginInvoke(new Action(() => Paint(window, Look.WindowsIsLight(), SystemParameters.HighContrast)));
        SystemEvents.UserPreferenceChanged += repaint;
        window.Closed += (sender, args) => SystemEvents.UserPreferenceChanged -= repaint;
        window.SourceInitialized += (sender, args) => Paint(window, Look.WindowsIsLight(), SystemParameters.HighContrast);
    }

    public static void Paint(Window window, bool light, bool contrast)
    {
        foreach (var color in contrast ? SystemPalette() : Palette(light)) window.Resources[color.Key] = new SolidColorBrush(color.Value);
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        var darkTitle = !light && !contrast ? 1 : 0;
        DwmSetWindowAttribute(handle, ImmersiveDarkMode, ref darkTitle, sizeof(int));
    }

    public static Dictionary<string, Color> Palette(bool light)
    {
        return new Dictionary<string, Color>
        {
            { Page, Hex(light ? "#FFF3F3F3" : "#FF202020") },
            { Ink, Hex(light ? "#E4000000" : "#FFFFFFFF") },
            { QuietInk, Hex(light ? "#9E000000" : "#C5FFFFFF") },
            { Card, Hex(light ? "#B3FFFFFF" : "#0DFFFFFF") },
            { CardBorder, Hex(light ? "#0F000000" : "#19000000") },
            { Divider, Hex(light ? "#0F000000" : "#15FFFFFF") },
            { "Control", Hex(light ? "#B3FFFFFF" : "#0FFFFFFF") },
            { "ControlHover", Hex(light ? "#80F9F9F9" : "#15FFFFFF") },
            { "ControlBorder", Hex(light ? "#29000000" : "#18FFFFFF") },
            { "BoxBorder", Hex(light ? "#72000000" : "#8BFFFFFF") },
            { "Hover", Hex(light ? "#0A000000" : "#0FFFFFFF") },
            { "Pressed", Hex(light ? "#06000000" : "#0AFFFFFF") },
            { "Selected", Hex(light ? "#0A000000" : "#0FFFFFFF") },
            { "Flyout", Hex(light ? "#FFF9F9F9" : "#FF2C2C2C") },
            { "FlyoutBorder", Hex(light ? "#1A000000" : "#33000000") },
            { Accent, AccentShade(light ? DarkShadeOfAccent : LightShadeOfAccent) },
            { AccentInk, light ? Colors.White : Colors.Black },
            { Danger, Hex(light ? "#FFC42B1C" : "#FFFF99A4") },
            { Skyline, Hex(light ? "#FF006699" : "#FF4AA3C7") },
        };
    }

    public static Dictionary<string, Color> SystemPalette()
    {
        return new Dictionary<string, Color>
        {
            { Page, SystemColors.WindowColor },
            { Ink, SystemColors.WindowTextColor },
            { QuietInk, SystemColors.WindowTextColor },
            { Card, SystemColors.WindowColor },
            { CardBorder, SystemColors.WindowTextColor },
            { Divider, SystemColors.WindowTextColor },
            { "Control", SystemColors.ControlColor },
            { "ControlHover", SystemColors.ControlColor },
            { "ControlBorder", SystemColors.ControlTextColor },
            { "BoxBorder", SystemColors.ControlTextColor },
            { "Hover", Colors.Transparent },
            { "Pressed", Colors.Transparent },
            { "Selected", Colors.Transparent },
            { "Flyout", SystemColors.WindowColor },
            { "FlyoutBorder", SystemColors.WindowTextColor },
            { Accent, SystemColors.HighlightColor },
            { AccentInk, SystemColors.HighlightTextColor },
            { Danger, SystemColors.WindowTextColor },
            { Skyline, SystemColors.WindowTextColor },
        };
    }

    static Color AccentShade(int shade)
    {
        var shades = Registry.GetValue(AccentKey, "AccentPalette", null) as byte[];
        if (shades == null || shades.Length < (shade + 1) * 4) return SystemParameters.WindowGlassColor;
        return Color.FromRgb(shades[shade * 4], shades[shade * 4 + 1], shades[shade * 4 + 2]);
    }

    static Color Hex(string color)
    {
        return (Color)ColorConverter.ConvertFromString(color);
    }
}
