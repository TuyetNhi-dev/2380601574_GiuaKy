import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import 'api.dart';
import 'dev_http_overrides.dart';
import 'screens/exam_list_screen.dart';
import 'screens/login_screen.dart';
import 'theme.dart';

final navigatorKey = GlobalKey<NavigatorState>();

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  if (kDebugMode) HttpOverrides.global = DevHttpOverrides();

  final loggedIn = await Api.loadToken();
  Api.onUnauthorized = () => navigatorKey.currentState?.pushAndRemoveUntil(
        MaterialPageRoute(builder: (_) => const LoginScreen()),
        (_) => false,
      );

  runApp(MaterialApp(
    title: 'TOEIC Reading',
    debugShowCheckedModeBanner: false,
    navigatorKey: navigatorKey,
    theme: buildTheme(),
    home: loggedIn ? const ExamListScreen() : const LoginScreen(),
  ));
}
