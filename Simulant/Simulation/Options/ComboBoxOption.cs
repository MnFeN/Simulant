using Simulant.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.Simulation.Options
{
    public class ComboBoxOption<T> : SimOption<T>
    {
        private readonly (T Value, string Label)[] _options;

        public ComboBoxOption(string propName, string labelText, T defaultValue, (T Value, string Label)[] options, string hint = null)
            : base(propName, labelText, defaultValue, hint)
        {
            _options = options;
        }

        private int IndexOf(T value)
            => Array.FindIndex(_options, option => EqualityComparer<T>.Default.Equals(option.Value, value));

        protected override Control CreateControl(OptionEditor editor)
        {
            var index = IndexOf(_default);
            if (index < 0)
                throw new KeyNotFoundException($"选项「{_labelText}」不包含默认值「{_default}」。");

            var comboBox = new ComboBoxEx();
            comboBox.AccessibleName = _labelText;
            editor.ApplyStyle(comboBox);
            comboBox.Items.AddRange(_options.Select(option => " " + option.Label).ToArray());
            comboBox.SelectedIndex = index;
            return comboBox;
        }

        internal override T GetValue()
            => Control is ComboBox comboBox && comboBox.SelectedIndex >= 0 ? _options[comboBox.SelectedIndex].Value : _default;

        protected override void SetValue(T value)
        {
            var index = IndexOf(value);
            if (index < 0)
                throw new ArgumentException($"选项「{_labelText}」已不支持配置中的取值。");

            ((ComboBox)Control).SelectedIndex = index;
        }
    }
}
