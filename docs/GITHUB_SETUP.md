# GitHub repository and future updates

Account supplied by Gio: `giomantua6`.

Published repository: https://github.com/giomantua6/Purrscan

The project has been uploaded to the `main` branch. The confidential peer contribution forms remain excluded. To publish future changes from this folder, review `git status`, stage only the intended files, commit them, and run `git push`.

## Original setup steps for reference

1. Sign in to https://github.com/new as `giomantua6`.
2. Create a repository named `Purrscan`. Use Public if your instructor needs access without an invitation; otherwise use Private and grant the instructor access.
3. Leave the GitHub options to add README, .gitignore, and license unchecked because the local project already has files.
4. In PowerShell from this project folder, run:

```powershell
git status
git remote -v
git push -u origin main
```

If `origin` is absent, add it first:

```powershell
git remote add origin https://github.com/giomantua6/Purrscan.git
```

Follow Git's browser authentication prompt if shown. Do not paste a password or token into this document or chat. If a repository with this name already exists and contains work, inspect it before choosing a new empty repository or integrating histories.

After the push, open https://github.com/giomantua6/Purrscan and verify that README, DATASETS.md, the PPT and source folders are visible. Use that verified URL in the portfolio submission. The confidential peer form lives in ignored `SubmissionPrivate/` and must be uploaded directly to the instructor.
