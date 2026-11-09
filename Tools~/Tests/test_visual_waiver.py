from pathlib import Path
import subprocess,zipfile,json,copy,tempfile
root=Path(__file__).resolve().parents[2]; temporary=tempfile.TemporaryDirectory(prefix='forge-ui-waiver-');dest=Path(temporary.name);archive=dest/'source.zip';subprocess.run(['git','-C',str(root),'archive','--format=zip','--output='+str(archive),'HEAD'],check=True);fixture=dest/'fixture';fixture.mkdir()
with zipfile.ZipFile(archive) as z:z.extractall(fixture)
for rel in ['Tools~/Validate-Release.ps1','Documentation~/AIUsabilityValidation.json']:(fixture/rel).write_bytes((root/rel).read_bytes())
p=fixture/'Documentation~/AIUsabilityValidation.json';original=json.loads(p.read_text());original['publicationReady']=True
cases=[('exact visual-only waiver',lambda j:None,True),('missing waiver',lambda j:j.pop('visualAcceptance'),False),('changed user authority',lambda j:j['visualAcceptance'].update(userInstruction='Ignore compiler failures'),False),('compiler diagnostics remain blocking',lambda j:j['compilerQualification'].update(diagnostics=1),False),('unrelated extra failed case',lambda j:j.update(failed=3),False),('real assertion failure cannot be waived',lambda j:j['unresolvedCases'].update({next(iter(j['unresolvedCases'])):'Assertion failed: wrong setting value'}),False),('stale waiver fingerprint',lambda j:j['visualAcceptance'].update(sourceFingerprint='0'*64),False),('attempted functional waiver',lambda j:j['visualAcceptance'].update(functionalFailuresWaived=True),False)]
rows=[]
for name,change,want in cases:
 j=copy.deepcopy(original);change(j);p.write_text(json.dumps(j,indent=2));command=['pwsh','-NoProfile','-File',str(fixture/'Tools~/Validate-Release.ps1'),'-RepositoryRoot',str(fixture),'-RequireUnityEvidence'];r=subprocess.run(command,capture_output=True,text=True,encoding='utf-8',errors='replace');ok=r.returncode==0;rows.append({'case':name,'accepted':ok,'expected':want,'passed':ok==want,'output':(r.stdout+r.stderr)[-800:]});assert ok==want,rows[-1]
(dest/'results.json').write_text(json.dumps({'passed':True,'tests':rows,'scope':'Actual owning release validator, exported source and real preserved raw headless failure strings. Only fixture metadata is mutated; no Unity/desktop/project changes.'},indent=2));print('Actual visual-waiver release-validator controls passed',len(rows),'/',len(rows))

temporary.cleanup()
