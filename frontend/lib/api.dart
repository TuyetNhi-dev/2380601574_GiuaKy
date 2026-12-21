import 'dart:convert';

import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';

import 'models.dart';

/// Máy ảo Android gọi máy host qua 10.0.2.2; port HTTPS của TOEIC.Web.Host là 44311.
/// Đổi khi chạy: flutter run --dart-define=API_BASE=https://...
const apiBase = String.fromEnvironment('API_BASE', defaultValue: 'https://10.0.2.2:44311');

class ApiException implements Exception {
  final String message;
  final bool unauthorized;
  ApiException(this.message, {this.unauthorized = false});
  @override
  String toString() => message;
}

/// Gọi API ABP, gắn JWT và bóc lớp vỏ {result, success, error}.
class Api {
  static const _tokenKey = 'access_token';
  static String? _token;

  /// Được gọi khi token hết hạn / không hợp lệ (401) để quay về màn đăng nhập.
  static void Function()? onUnauthorized;

  static Future<bool> loadToken() async {
    _token = (await SharedPreferences.getInstance()).getString(_tokenKey);
    return _token != null;
  }

  static Future<void> clearToken() async {
    _token = null;
    await (await SharedPreferences.getInstance()).remove(_tokenKey);
  }

  static Future<void> login(String email, String password) async {
    final r = await _send('POST', '/api/TokenAuth/Authenticate',
        {'userNameOrEmailAddress': email, 'password': password});
    _token = r['accessToken'];
    await (await SharedPreferences.getInstance()).setString(_tokenKey, _token!);
  }

  static Future<List<StudentExam>> getExams() async =>
      ((await _app('GET', 'GetExams')) as List).map((e) => StudentExam.fromJson(e)).toList();

  static Future<int> start(int examId) async => await _app('POST', 'Start', {'id': examId});

  static Future<Attempt> getAttempt(int attemptId) async =>
      Attempt.fromJson(await _app('GET', 'GetAttempt?id=$attemptId'));

  static Future<void> saveAnswer(int attemptId, int questionId, String? label) =>
      _app('POST', 'SaveAnswer', {'attemptId': attemptId, 'questionId': questionId, 'selectedLabel': label});

  static Future<void> submit(int attemptId) => _app('POST', 'Submit', {'id': attemptId});

  static Future<AttemptResult> getResult(int attemptId) async =>
      AttemptResult.fromJson(await _app('GET', 'GetResult?id=$attemptId'));

  static Future<dynamic> _app(String method, String action, [Object? body]) =>
      _send(method, '/api/services/app/StudentExam/$action', body);

  static Future<dynamic> _send(String method, String path, [Object? body]) async {
    final request = http.Request(method, Uri.parse('$apiBase$path'))
      ..headers['Content-Type'] = 'application/json'
      ..headers['Accept'] = 'application/json';
    if (_token != null) request.headers['Authorization'] = 'Bearer $_token';
    if (body != null) request.body = jsonEncode(body);

    final http.Response response;
    try {
      response = await http.Response.fromStream(await request.send().timeout(const Duration(seconds: 20)));
    } catch (_) {
      throw ApiException('Không kết nối được máy chủ ($apiBase).');
    }

    final json = response.body.isEmpty ? null : jsonDecode(utf8.decode(response.bodyBytes));
    if (response.statusCode == 401 || (json is Map && json['unAuthorizedRequest'] == true)) {
      if (_token != null) {
        await clearToken();
        onUnauthorized?.call();
      }
      throw ApiException(json?['error']?['message'] ?? 'Phiên đăng nhập đã hết hạn.', unauthorized: true);
    }
    if (json is Map && json['success'] == false) {
      throw ApiException(json['error']?['message'] ?? 'Có lỗi xảy ra.');
    }
    if (response.statusCode >= 400) throw ApiException('Lỗi máy chủ (${response.statusCode}).');
    return json is Map ? json['result'] : json;
  }
}
