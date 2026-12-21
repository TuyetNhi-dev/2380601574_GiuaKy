import 'dart:io';

/// Chỉ dùng ở bản debug: chấp nhận chứng chỉ dev (localhost) của ASP.NET Core
/// khi máy ảo gọi máy host qua 10.0.2.2. Bản release không bật.
class DevHttpOverrides extends HttpOverrides {
  @override
  HttpClient createHttpClient(SecurityContext? context) => super.createHttpClient(context)
    ..badCertificateCallback = (cert, host, port) => host == '10.0.2.2';
}
