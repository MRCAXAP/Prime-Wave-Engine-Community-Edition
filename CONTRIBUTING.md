# Contributing to Prime Wave Engine Community Edition

Thank you for your interest! Please also read the [Code of Conduct](CODE_OF_CONDUCT.md) and [docs/FIRST_STEPS.md](docs/FIRST_STEPS.md).

## 1. General provisions

1.1. PWE CE is a version of Prime Wave Engine designed for collaborative development and improvements by the community.
1.2. Anyone with the necessary skills and willingness to follow these rules may participate.
1.3. Participation is voluntary and does not guarantee any form of compensation.
1.4. Submitting suggestions or modifications does not guarantee their acceptance into the project.

## 2. Contributor requirements

2.1. Treat other developers with respect.
2.2. Follow the project's rules and the licenses of any materials you use.
2.3. Submit clear, understandable, and functional changes.
2.4. Intentionally damaging the source code, disrupting development, or submitting deliberately malicious modifications is prohibited.

## 3. Source code modification rules

3.1. Modifications should follow the architecture and principles of PWE CE ([docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)).
3.2. Major features should be discussed with the maintainers (open an Issue) before implementation.
3.3. Removing or modifying copyright notices without authorization is prohibited.
3.4. Changes must not intentionally break existing functionality.
3.5. Add clear comments where necessary: explain how and why the code works, not what each line says.
3.6. Hidden features, unauthorized data collection, or other unwanted behavior must not be introduced.

## 4. Submitting changes

4.1. All source code contributions are submitted through Pull Requests.
4.2. Each Pull Request must include: a brief description of the changes; the reason for them; a list of affected components; information about testing performed. The PR template asks for exactly this.
4.3. Maintainers may reject contributions that do not meet project requirements.
4.4. Changes are not part of the official PWE CE release until reviewed and accepted.

Before opening a PR: `cd Tests && dotnet run` must report `0 failed`; if you touched the editor, build it on Windows and say what you tried by hand. If you add an engine function to `Game.Host`, regenerate `Core/HostNames.cs` with `python Tools/GenHostNames.py`.

## 5. PWE CE limitations

5.1. PWE CE is an independent Community Edition and does not provide access to proprietary components of the main Prime Wave Engine version.
5.2. Do not present PWE CE as the official full version of Prime Wave Engine.
5.3. Proprietary technologies and developments from the main version may not be used without explicit authorization.
5.4. Participation in PWE CE does not grant access or rights to the proprietary source code of Prime Wave Engine.

## 6. Authorship and recognition

6.1. Contributors retain authorship of their original contributions, subject to the applicable project license.
6.2. Accepted contributions may be listed in the contribution history and contributor list.
6.3. An accepted contribution does not grant ownership of the entire project.

## 7. Rule violations

7.1. Maintainers may reject contributions that violate these rules.
7.2. In serious or repeated cases, contributors may lose permission to submit changes.
7.3. Decisions on contribution acceptance and moderation are made by the PWE CE maintainers.

> The project is licensed under the Mozilla Public License (MPL), see [LICENSE](LICENSE). By submitting a Pull Request you agree that your contribution is distributed under that license.
