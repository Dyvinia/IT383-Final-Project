using UnityEngine;
using UnityEngine.UIElements;

public static class Utils {

    extension<T>(T o) where T : Object {
        public T? N => o == null ? null : o;
    }

    extension(VisualElement element) {
        public bool Displayed {
            get => (element.style.display.keyword == StyleKeyword.Null ? element.resolvedStyle.display : element.style.display.value) != DisplayStyle.None;
            set => element.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
