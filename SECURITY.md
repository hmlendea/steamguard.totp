# Security Policy

This document outlines the security policy for the SteamGuard.TOTP library. It describes supported versions, how to report vulnerabilities, the scope of security concerns, and the coordinated disclosure process.

## 📑 Table of Contents

- [Supported Versions](#supported-versions)
- [Reporting a Vulnerability](#reporting-a-vulnerability)
- [Scope](#scope)
- [Disclosure Policy](#disclosure-policy)
- [Automated Security Scanning](#automated-security-scanning)
- [Safe Harbour](#safe-harbour)
- [Recognition](#recognition)

## 🛡️ Supported Versions

Use this table to indicate which project versions currently receive security maintenance.

| Version | Distribution Channel | Supported |
|---------|--------------------|-----------|
| Latest version | NuGet | ✅ |
| Latest version | GitHub Releases | ✅ |
| Latest version | Unofficial third-party distribution channels | ❌ |
| Preceding versions | Any distribution channel | ❌ |

## 🚨 Reporting a Vulnerability

Please do not disclose suspected vulnerabilities publicly before maintainers have had an opportunity to validate and remediate them.

To report a vulnerability:
- [GitHub Security Advisories](https://github.com/hmlendea/steamguard.totp/security/advisories)
- Contact the maintainers directly

## 📌 Scope

The original maintainers are not responsible for changes, modifications, or security issues introduced by downstream forks.

The subsequent report categories are in scope for this repository:
- Security vulnerabilities in the SteamGuard.TOTP library source code
- Security vulnerabilities in the SteamGuard.TOTP NuGet package

The subsequent categories are out of scope unless explicitly stated to the contrary:
- Vulnerabilities in third-party dependencies (report to the respective project)
- Vulnerabilities in consuming applications that use the library
- Issues requiring physical, network, or social engineering access to the reporter's own systems

## 📢 Disclosure Policy

This project follows coordinated disclosure:
1. Vulnerabilities are investigated privately.
2. A remediation plan is prepared and validated.
3. Public disclosure is published after a fix, mitigation, or agreed risk decision is available.
4. Credit is attributed in accordance with reporter preference and project policy.

## 🔍 Automated Security Scanning

This repository runs automated security scans on pushes and pull requests to `master`, and on a weekly schedule. The scan includes:
- **Vulnerable dependency packages** NuGet packages are checked, including transitive dependencies, against the GitHub Advisory Database.
- **C# source code** CodeQL analyses the library source for security weaknesses and publishes the results as code-scanning alerts.

Results are published to the [Security](https://github.com/hmlendea/steamguard.totp/security) tab and the [Actions](https://github.com/hmlendea/steamguard.totp/actions/workflows/security.yml) workflow page.

## 🧾 Safe Harbour

If your investigation is conducted in good faith, confined to authorised scope, and disclosed responsibly, the maintainers will not pursue action for policy-compliant activity.

## 🙏 Recognition

We appreciate responsible disclosure. Reporters who desire public attribution may be acknowledged in release notes, advisories, or a dedicated acknowledgements section.