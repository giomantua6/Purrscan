"""Run feedback retraining with this PC's configured paths, after dataset preparation."""
import json,pathlib,subprocess,sys
root=pathlib.Path(__file__).resolve().parent
config=json.loads((root/'local_config.json').read_text())
audit_path=root/'prepared/audit.json'
if not audit_path.exists():raise SystemExit('Run prepare_dataset.py first.')
audit=json.loads(audit_path.read_text())
if not audit['can_train_all_model_classes']:raise SystemExit('Training blocked: incomplete dataset or split. Missing breeds: '+', '.join(audit['missing_classes'])+'. See prepared/audit.json.')
if audit.get('prepared_root'):
 for key,split in [('training_dir','train'),('validation_dir','validation'),('test_dir','test')]:config[key]=str(pathlib.Path(audit['prepared_root'])/split)
records=list(pathlib.Path(config['feedback_dir']).glob('*/metadata.json'))
if not records:raise SystemExit('No confirmed feedback yet. Use Yes, Save in the app on real photos before retraining.')
cmd=[sys.executable,str(root/'train_feedback.py')]
for key in ('feedback_dir','training_dir','validation_dir','base_model','labels','output_dir'):cmd.extend(['--'+key.replace('_','-'),config[key]])
subprocess.run(cmd,check=True)
