# TimeLogger

TimeLogger est une application tray Windows (WinForms / .NET Framework 4.8) qui rappelle à intervalles réguliers de saisir l'activité en cours et permet de générer un rapport de fin de journée.

L'application est désormais distribuée par **ClickOnce par utilisateur** : aucune élévation administrateur n'est nécessaire.

## Prérequis

- Windows 10/11 (ou Windows 8.1+) avec **.NET Framework 4.8** déjà installé.
- Aucun droit administrateur.
- Aucun service Windows, aucun MSI, aucun `.vdproj`.

## Publier

Depuis un **Developer Command Prompt for Visual Studio** :

```cmd
cd TimeLogger
msbuild TimeLoggerApp\TimeLoggerApp.csproj /t:publish /p:Configuration=Release
```

Le résultat est dans :

```text
TimeLogger\TimeLoggerApp\bin\Release\publish\
```

La publication depuis l'interface de Visual Studio est déconseillée : certaines versions (17.12+, 18.x) échouent avec `Could not find a part of the path '...\app.publish\Application Files'` et l'assistant réécrit les réglages de sécurité. Utilise la commande ci-dessus, qui est fiable et conserve le full trust / l'absence de bootstrapper.

`BootstrapperEnabled=false` : aucun `setup.exe` n'est généré, donc aucune installation du runtime .NET avec élévation. L'utilisateur ouvre directement `TimeLoggerApp.application`.

Le manifeste ne définit pas `TargetZone` : ClickOnce applique donc **Full Trust** par défaut. C'est nécessaire pour écrire dans `HKCU`, utiliser SQLite et appeler `Process.GetProcessesByName`. Ne pas remettre `TargetZone=LocalIntranet`, qui lancerait l'application en confiance partielle et provoquerait une `SecurityException`.

## Installer chez un utilisateur

Copier tout le dossier publié puis double-cliquer sur :

```text
TimeLoggerApp.application
```

ClickOnce installe l'application dans :

```text
%LOCALAPPDATA%\Apps\2.0\...
```

et crée les raccourcis dans le menu démarrage de l'utilisateur courant.

## Données utilisateur

Toutes les données modifiables sont dans le profil de l'utilisateur :

```text
%APPDATA%\TimeLogger\
    database.db      # logs + rapports
    Config.xml       # Intervalle et heure du rapport
    database.db-wal  # fichiers SQLite temporaires
    database.db-shm
```

`Config.xml` est copié depuis le modèle `Config\Config.xml` au premier lancement. S'il est absent ou corrompu, une copie de sauvegarde `.bak` est conservée et un fichier par défaut est recréé.

## Démarrage automatique

Le démarrage avec Windows est **activé dès le premier lancement**. Il peut être désactivé à tout moment depuis le menu de l'icône tray : **Start with Windows (on/off)**. Le choix est mémorisé dans `%APPDATA%\TimeLogger\Config.xml` (`StartWithWindows`), donc le désactiver ne se réactive pas au lancement suivant.

Il écrit uniquement dans :

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run\TimeLogger
```

La commande utilisée pointe de préférence vers le raccourci ClickOnce `.appref-ms` du menu démarrage, qui suit automatiquement la version installée. À défaut, elle pointe vers l'exe courant.

Aucune clé `HKLM`, aucun dossier `Program Files` : aucun droit admin.

Note : l'application démarre **à la connexion de l'utilisateur**, pas avant le login. C'est volontaire, car le formulaire de saisie doit s'afficher dans la session de l'utilisateur.

## Mises à jour

Les mises à jour ClickOnce sont activées (`UpdateEnabled=true`, `UpdateMode=Foreground`) : le raccourci du menu démarrage et le démarrage automatique pointent vers le `.application`, qui vérifie donc la version publiée à chaque lancement.

Pour distribuer depuis un partage réseau plutôt qu'un dossier local :

1. Remplacer `PublishUrl` par le chemin UNC du partage.
2. Ajouter `InstallUrl` et `UpdateUrl` pointant sur le même partage.
3. Incrémenter `ApplicationVersion` / `ApplicationRevision` à chaque publication.

Le fichier de configuration reste dans `%APPDATA%`, donc les paramètres de l'utilisateur survivent aux mises à jour.

## Désinstallation

- `Paramètres` → `Applications` → `TimeLogger` → `Désinstaller`, ou
- désactiver **Start with Windows** depuis le menu tray avant la désinstallation.

Les données dans `%APPDATA%\TimeLogger` ne sont pas supprimées automatiquement.

## Changements par rapport à l'ancienne version

- Suppression du projet `TimeLoggerSetup` (MSI/.vdproj) et de ses clés `HKLM`/`Program Files`.
- Suppression du projet `TimeLoggerService` (service Windows vide et non installé).
- Publication ClickOnce per-user sans bootstrapper elevated.
- Configuration et base SQLite déplacées dans le profil utilisateur.
- Requêtes SQLite paramétrées et connexions correctement fermées (WAL + `busy_timeout`).
- Option de démarrage au login directement dans le menu tray.
