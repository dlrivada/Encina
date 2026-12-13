```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.78 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                            | Job        | IterationCount | LaunchCount | WarmupCount | Mean          | Error      | StdDev       | Median        | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |------------ |--------------:|-----------:|-------------:|--------------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 3           |  10,462.26 ns |  59.046 ns |    30.882 ns |  10,466.30 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 3           |  13,749.39 ns | 367.379 ns |   242.998 ns |  13,795.57 ns |  1.314 |    0.02 | 0.8240 | 0.0153 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 3           | 116,379.77 ns | 614.379 ns |   406.374 ns | 116,380.57 ns | 11.124 |    0.05 | 4.5166 | 0.3662 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     145.70 ns |   0.602 ns |     0.398 ns |     145.60 ns |  0.014 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     | 3           |     232.48 ns |   1.019 ns |     0.606 ns |     232.42 ns |  0.022 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     | 3           |      22.08 ns |   0.303 ns |     0.201 ns |      22.01 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     | 3           |      22.08 ns |   0.396 ns |     0.236 ns |      22.09 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     | 3           |     310.20 ns |   2.017 ns |     1.201 ns |     309.75 ns |  0.030 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     202.74 ns |   2.775 ns |     1.836 ns |     202.27 ns |  0.019 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
|                                   |            |                |             |             |               |            |              |               |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | MediumRun  | 15             | 2           | 10          |  10,755.43 ns |  80.996 ns |   118.723 ns |  10,716.98 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | MediumRun  | 15             | 2           | 10          |  14,031.06 ns | 146.855 ns |   219.806 ns |  14,042.85 ns |  1.305 |    0.02 | 0.8240 | 0.0153 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | MediumRun  | 15             | 2           | 10          | 116,683.86 ns | 853.156 ns | 1,276.964 ns | 116,227.32 ns | 10.850 |    0.17 | 4.5166 | 0.3662 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | MediumRun  | 15             | 2           | 10          |     147.15 ns |   1.528 ns |     2.142 ns |     147.45 ns |  0.014 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | MediumRun  | 15             | 2           | 10          |     232.34 ns |   1.684 ns |     2.415 ns |     231.73 ns |  0.022 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | MediumRun  | 15             | 2           | 10          |      23.26 ns |   0.887 ns |     1.327 ns |      22.50 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | MediumRun  | 15             | 2           | 10          |      22.41 ns |   0.246 ns |     0.354 ns |      22.31 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | MediumRun  | 15             | 2           | 10          |     303.49 ns |   1.419 ns |     1.990 ns |     303.31 ns |  0.028 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | MediumRun  | 15             | 2           | 10          |     201.97 ns |   1.937 ns |     2.899 ns |     202.15 ns |  0.019 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
