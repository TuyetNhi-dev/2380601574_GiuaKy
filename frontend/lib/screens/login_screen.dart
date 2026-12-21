import 'package:material_ui/material_ui.dart';

import '../api.dart';
import '../theme.dart';
import 'exam_list_screen.dart';

class LoginScreen extends StatefulWidget {
  const LoginScreen({super.key});

  @override
  State<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends State<LoginScreen> {
  final _email = TextEditingController();
  final _password = TextEditingController();
  bool _busy = false;
  bool _showPassword = false;
  String? _error;

  Future<void> _submit() async {
    if (_email.text.trim().isEmpty || _password.text.isEmpty) {
      setState(() => _error = 'Vui lòng nhập email và mật khẩu.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await Api.login(_email.text.trim(), _password.text);
      if (!mounted) return;
      Navigator.of(context).pushReplacement(MaterialPageRoute(builder: (_) => const ExamListScreen()));
    } on ApiException catch (e) {
      setState(() => _error = e.message.startsWith('Không kết nối')
          ? e.message
          : 'Email hoặc mật khẩu chưa đúng. Vui lòng thử lại.');
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.all(AppSpace.page),
          children: [
            const SizedBox(height: AppSpace.xl),
            Align(
              alignment: Alignment.centerLeft,
              child: Container(
                width: 64,
                height: 64,
                alignment: Alignment.center,
                decoration: BoxDecoration(color: AppColors.primaryContainer, borderRadius: BorderRadius.circular(AppRadius.lg)),
                child: const Icon(Icons.menu_book_rounded, color: AppColors.primary, size: 32),
              ),
            ),
            const SizedBox(height: AppSpace.md),
            Text('TOEIC Reading', style: AppText.headlineLg),
            const SizedBox(height: AppSpace.xs),
            Text('Đăng nhập để làm bài thi', style: AppText.bodyMd.copyWith(color: AppColors.muted)),
            const SizedBox(height: AppSpace.lg),
            Text('Email', style: AppText.labelLg.copyWith(color: AppColors.onSurface)),
            const SizedBox(height: AppSpace.sm),
            TextField(
              controller: _email,
              keyboardType: TextInputType.emailAddress,
              autofillHints: const [AutofillHints.email],
              textInputAction: TextInputAction.next,
              decoration: const InputDecoration(hintText: 'ten@student.edu.vn', prefixIcon: Icon(Icons.mail_outline)),
            ),
            const SizedBox(height: AppSpace.md),
            Text('Mật khẩu', style: AppText.labelLg.copyWith(color: AppColors.onSurface)),
            const SizedBox(height: AppSpace.sm),
            TextField(
              controller: _password,
              obscureText: !_showPassword,
              autofillHints: const [AutofillHints.password],
              onSubmitted: (_) => _submit(),
              decoration: InputDecoration(
                prefixIcon: const Icon(Icons.lock_outline),
                suffixIcon: IconButton(
                  tooltip: _showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu',
                  icon: Icon(_showPassword ? Icons.visibility_off_outlined : Icons.visibility_outlined),
                  onPressed: () => setState(() => _showPassword = !_showPassword),
                ),
              ),
            ),
            if (_error != null) ...[
              const SizedBox(height: AppSpace.md),
              Container(
                padding: const EdgeInsets.all(AppSpace.md),
                decoration: BoxDecoration(color: AppColors.errorContainer, borderRadius: BorderRadius.circular(AppRadius.md)),
                child: Text(_error!, style: AppText.bodyMd.copyWith(color: AppColors.onErrorContainer)),
              ),
            ],
            const SizedBox(height: AppSpace.lg),
            FilledButton(
              onPressed: _busy ? null : _submit,
              child: _busy
                  ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.onPrimary))
                  : const Text('Đăng nhập'),
            ),
          ],
        ),
      ),
    );
  }
}
