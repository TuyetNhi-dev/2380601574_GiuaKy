import 'package:google_fonts/google_fonts.dart';
import 'package:material_ui/material_ui.dart';

/// Màu, font, bo góc và khoảng cách lấy từ thiết kế mobile (app.txt).
class AppColors {
  static const primary = Color(0xFF0F766E);
  static const onPrimary = Color(0xFFFFFFFF);
  static const primaryContainer = Color(0xFFCCFBF1);
  static const onPrimaryContainer = Color(0xFF134E4A);
  static const background = Color(0xFFF0FDFA);
  static const surface = Color(0xFFFFFFFF);
  static const onSurface = Color(0xFF134E4A);
  static const surfaceContainer = Color(0xFFF1F5F9);
  static const muted = Color(0xFF475569);
  static const outline = Color(0xFFCCE7E3);
  static const accent = Color(0xFFD97706);
  static const accentContainer = Color(0xFFFEF3C7);
  static const onAccentContainer = Color(0xFF92400E);
  static const success = Color(0xFF12883E);
  static const successContainer = Color(0xFFDCFCE7);
  static const onSuccessContainer = Color(0xFF166534);
  static const error = Color(0xFFDC2626);
  static const errorContainer = Color(0xFFFEE2E2);
  static const onErrorContainer = Color(0xFF991B1B);
}

class AppRadius {
  static const sm = 8.0;
  static const md = 12.0;
  static const lg = 16.0;
  static const xl = 24.0;
}

class AppSpace {
  static const xs = 4.0;
  static const sm = 8.0;
  static const md = 16.0;
  static const lg = 24.0;
  static const xl = 32.0;
  static const page = 16.0;
}

/// Be Vietnam Pro cho tiêu đề, Noto Sans cho nội dung.
class AppText {
  static TextStyle headlineLg = GoogleFonts.beVietnamPro(fontSize: 24, height: 32 / 24, fontWeight: FontWeight.w700, color: AppColors.onSurface);
  static TextStyle headlineMd = GoogleFonts.beVietnamPro(fontSize: 20, height: 28 / 20, fontWeight: FontWeight.w600, color: AppColors.onSurface);
  static TextStyle titleLg = GoogleFonts.beVietnamPro(fontSize: 18, height: 26 / 18, fontWeight: FontWeight.w600, color: AppColors.onSurface);
  static TextStyle titleMd = GoogleFonts.beVietnamPro(fontSize: 16, height: 24 / 16, fontWeight: FontWeight.w600, color: AppColors.onSurface);
  static TextStyle bodyLg = GoogleFonts.notoSans(fontSize: 16, height: 24 / 16, color: AppColors.onSurface);
  static TextStyle bodyMd = GoogleFonts.notoSans(fontSize: 14, height: 20 / 14, color: AppColors.onSurface);
  static TextStyle hint = GoogleFonts.notoSans(fontSize: 13, height: 20 / 13, fontStyle: FontStyle.italic, color: AppColors.muted);
  static TextStyle labelLg = GoogleFonts.beVietnamPro(fontSize: 14, height: 20 / 14, fontWeight: FontWeight.w600, letterSpacing: 0.1);
  static TextStyle labelMd = GoogleFonts.notoSans(fontSize: 12, height: 16 / 12, fontWeight: FontWeight.w500, letterSpacing: 0.2, color: AppColors.muted);
}

ThemeData buildTheme() {
  final buttonShape = RoundedRectangleBorder(borderRadius: BorderRadius.circular(AppRadius.md));
  return ThemeData(
    colorScheme: ColorScheme.fromSeed(
      seedColor: AppColors.primary,
      primary: AppColors.primary,
      onPrimary: AppColors.onPrimary,
      primaryContainer: AppColors.primaryContainer,
      surface: AppColors.surface,
      onSurface: AppColors.onSurface,
      error: AppColors.error,
    ),
    scaffoldBackgroundColor: AppColors.background,
    textTheme: GoogleFonts.notoSansTextTheme(),
    appBarTheme: AppBarTheme(
      backgroundColor: AppColors.surface,
      foregroundColor: AppColors.onSurface,
      elevation: 0,
      scrolledUnderElevation: 0,
      titleTextStyle: AppText.titleLg,
      shape: const Border(bottom: BorderSide(color: AppColors.outline)),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(minimumSize: const Size(48, 48), shape: buttonShape, textStyle: AppText.labelLg),
    ),
    outlinedButtonTheme: OutlinedButtonThemeData(
      style: OutlinedButton.styleFrom(
        minimumSize: const Size(48, 48),
        shape: buttonShape,
        textStyle: AppText.labelLg,
        foregroundColor: AppColors.onSurface,
        side: const BorderSide(color: AppColors.outline),
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: AppColors.surface,
      border: OutlineInputBorder(borderRadius: BorderRadius.circular(AppRadius.md), borderSide: const BorderSide(color: AppColors.outline)),
      enabledBorder: OutlineInputBorder(borderRadius: BorderRadius.circular(AppRadius.md), borderSide: const BorderSide(color: AppColors.outline)),
    ),
  );
}
