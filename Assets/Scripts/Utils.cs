using UnityEngine;

public static class Utils {

    extension<T>(T o) where T : Object {
        public T? N => o == null ? null : o;
    }
}
