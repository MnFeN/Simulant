using Simulant.UI;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.Simulation.Options
{
    public class ComboBoxOption<T> : SimOption<T>
    {
        private readonly Map<T> _options;
        private T _valueWithoutControl;
        public ComboBoxOption(string propName, string labelText, T defaultValue, Map<T> options, string hint = null)
        {
            _options = options;
            PropertyName = propName;
            _labelText = labelText;
            _default = defaultValue;
            _valueWithoutControl = defaultValue;
            _hint = hint;
        }

        protected override Control CreateControl(OptionEditor editor)
        {
            var comboBox = new ComboBoxEx();
            comboBox.AccessibleName = _labelText;
            editor.ApplyStyle(comboBox);

            comboBox.Items.AddRange(_options.Values.Select(s => $" {s}").ToArray());

            if (_options.TryGetIndex((T)_default, out int index))
                comboBox.SelectedIndex = index;
            else
                throw new KeyNotFoundException("Default value not found in options: " + _default);

            return comboBox;
        }

        internal override T GetValue()
        {
            if (Control == null)
                return _valueWithoutControl;

            if (Control is ComboBox comboBox && _options.TryGetKeyAt(comboBox.SelectedIndex, out T key))
            {
                return key;
            }

            return _default;
        }

        protected override void SetValue(T value)
        {
            if (!_options.TryGetIndex(value, out var index))
                throw new System.ArgumentException($"选项「{_labelText}」已不支持配置中的取值。");

            if (Control == null)
                _valueWithoutControl = value;
            else
                ((ComboBox)Control).SelectedIndex = index;
        }
    }
}
