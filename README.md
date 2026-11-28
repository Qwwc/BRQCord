<div align="center">

<img src="./src/brq/assets/brq-logo.png" width="96" alt="BRQCord">

# BRQCord

**مود لديسكورد مبني على [Vencord](https://github.com/Vendicated/Vencord) و [Equicord](https://github.com/Equicord/Equicord)**

A Discord client mod with 370+ plugins, an Arabic interface and its own BRQ plugins.

### [⬇️ تحميل BRQCord للويندوز / Download for Windows](../../releases/latest/download/BRQCordInstaller.exe)

[![Discord](https://img.shields.io/badge/سيرفر_الدعم-Discord-5865F2?logo=discord&logoColor=white)](https://discord.gg/yCeYx44ckj)

</div>

## التثبيت

1. حمّل **BRQCordInstaller.exe** من الرابط فوق.
2. شغّله. إذا طلع لك تحذير Windows SmartScreen اضغط **More info** ثم **Run anyway** (البرنامج غير موقّع رقمياً).
3. اختر نسخ ديسكورد اللي تبيها (Discord / PTB / Canary) واضغط **تثبيت / تحديث**.
4. ديسكورد بيفتح لحاله، وبتلقى قسم **BRQCord** في الإعدادات.

**التحديث:** شغّل المثبّت مرة ثانية واضغط **تثبيت / تحديث**.
**الإزالة:** شغّل المثبّت واضغط **إزالة**، وديسكورد يرجع مثل ما كان.

## المميزات

- **كل بلقنز Vencord و Equicord** مرتّبة في أقسام (الفويس، الشات، الخصوصية، الشكل...).
- **واجهة عربية**: وصف كل البلقنز وإعداداتها مترجم، مع زر تبديل عربي / English.
- **لوحة BRQ** فوق يمين: ثبّت بلقنزك المفضّلة وشغّلها أو طفّها بضغطة.
- **بلقنز BRQ:**
  - **FakeDeafen**: زر يطلّعك مسوّي دفن للناس وأنت تسمع.
  - **QuestTasks**: زر "اختصار مهام" يكمّل المهام المتاحة عن طريق Questify.
  - **DesignMode**: زر "وضع التعديل" تعدّل فيه أي نص على شاشتك (يطلع عندك بس).
  - **TestMessages**: أمر `/testmsg` يعرض رسالة تجريبية عليها علامة واضحة (عندك بس).
  - **BRQInfo**: أمر `/brq` يعرض عدد البلقنز.

## الدعم

عندك مشكلة أو اقتراح؟ ادخل [سيرفر الدعم على ديسكورد](https://discord.gg/yCeYx44ckj).

## تنبيه

تعديل عميل ديسكورد يخالف [شروط استخدام ديسكورد](https://discord.com/terms)، وبعض البلقنز (مثل تكميل المهام تلقائياً) فيها خطر أكبر على الحساب. استخدمه على مسؤوليتك.

## البناء من المصدر

```sh
pnpm install --frozen-lockfile
pnpm build            # نسخة للتطوير
powershell -ExecutionPolicy Bypass -File installer/build.ps1 -Repo <owner>/BRQCord   # ملفات الإصدار في release/
```

## الرخصة والشكر

BRQCord مرخّص تحت [GPL-3.0-or-later](./LICENSE).
مبني على عمل [Vendicated و مطوّري Vencord](https://github.com/Vendicated/Vencord) و [فريق Equicord](https://github.com/Equicord/Equicord). كل الحقوق الأصلية محفوظة لأصحابها.
