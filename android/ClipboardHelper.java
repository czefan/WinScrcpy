import android.content.ClipData;
import android.os.IBinder;
import java.io.DataInputStream;
import java.io.File;
import java.lang.reflect.Method;
import java.nio.charset.StandardCharsets;

// Runs only under adb shell. Keep clipboard data off argv, stderr and disk.
public final class ClipboardHelper {
    static final int LIMIT = 512 * 1024;
    static Object service;
    static int user;

    static void init() throws Exception {
        IBinder binder = (IBinder) Class.forName("android.os.ServiceManager")
                .getMethod("getService", String.class).invoke(null, "clipboard");
        service = Class.forName("android.content.IClipboard$Stub")
                .getMethod("asInterface", IBinder.class).invoke(null, binder);
        user = (Integer) Class.forName("android.app.ActivityManager")
                .getMethod("getCurrentUser").invoke(null);
    }

    // Android versions add attributionTag and virtual device ID to the Binder call.
    static ClipData call(String name, ClipData clip) throws Exception {
        for (Method method : Class.forName("android.content.IClipboard").getMethods()) {
            if (!method.getName().equals(name)) continue;
            Class<?>[] types = method.getParameterTypes();
            Object[] args = new Object[types.length];
            int i = 0;
            if (clip != null) args[i++] = clip;
            args[i++] = "com.android.shell";
            if (i < types.length && types[i] == String.class) args[i++] = null;
            if (i < types.length) args[i++] = user;
            if (i < types.length) args[i++] = 0;
            if (i == types.length) return (ClipData) method.invoke(service, args);
        }
        throw new NoSuchMethodException();
    }

    static String read() throws Exception {
        ClipData clip = call("getPrimaryClip", null);
        if (clip == null || clip.getItemCount() != 1) return null;
        CharSequence text = clip.getItemAt(0).getText();
        return text == null ? null : text.toString();
    }

    public static void main(String[] args) {
        try {
            if (!new File(System.getenv("CLASSPATH")).delete()) throw new Exception();
            init();
            int length = Integer.parseInt(args[0]);
            if (length == -1) {
                String text = read();
                if (text == null || text.isEmpty()) {
                    System.out.print("EMPTY");
                } else {
                    byte[] bytes = text.getBytes(StandardCharsets.UTF_8);
                    if (bytes.length > LIMIT) System.out.print("LIMIT");
                    else {
                        System.out.print(bytes.length + ":");
                        System.out.print(android.util.Base64.encodeToString(bytes, android.util.Base64.NO_WRAP));
                    }
                }
            } else {
                if (length < 1 || length > LIMIT) throw new Exception();
                byte[] bytes = new byte[length];
                new DataInputStream(new android.util.Base64InputStream(System.in, android.util.Base64.NO_WRAP)).readFully(bytes);
                String text = new String(bytes, StandardCharsets.UTF_8);
                if (text.length() > 480 * 1024) throw new Exception();
                call("setPrimaryClip", ClipData.newPlainText(null, text));
                System.out.print(text.equals(read()) ? "OK" : "UNCONFIRMED");
            }
            System.out.flush();
        } catch (Throwable error) {
            System.exit(1);
        }
    }
}
