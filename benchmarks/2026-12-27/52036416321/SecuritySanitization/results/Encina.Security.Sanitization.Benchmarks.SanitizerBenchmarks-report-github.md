```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                            | Job        | IterationCount | LaunchCount | WarmupCount | Mean          | Error        | StdDev       | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |------------ |--------------:|-------------:|-------------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 3           |  15,421.03 ns |   182.898 ns |   120.976 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 3           |  21,455.46 ns |   252.687 ns |   167.137 ns |  1.391 |    0.01 | 0.8240 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 3           | 183,734.45 ns | 1,164.564 ns |   770.287 ns | 11.915 |    0.10 | 4.3945 | 0.2441 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     185.04 ns |     1.188 ns |     0.621 ns |  0.012 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     | 3           |     302.25 ns |     3.485 ns |     2.305 ns |  0.020 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     | 3           |      28.64 ns |     0.206 ns |     0.136 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     | 3           |      28.12 ns |     0.402 ns |     0.266 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     | 3           |     428.79 ns |     3.264 ns |     2.159 ns |  0.028 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     251.12 ns |     5.876 ns |     3.887 ns |  0.016 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
|                                   |            |                |             |             |               |              |              |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | MediumRun  | 15             | 2           | 10          |  15,536.32 ns |   127.432 ns |   190.735 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | MediumRun  | 15             | 2           | 10          |  21,632.39 ns |   133.666 ns |   200.065 ns |  1.393 |    0.02 | 0.8240 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | MediumRun  | 15             | 2           | 10          | 184,144.10 ns | 1,954.498 ns | 2,864.878 ns | 11.854 |    0.23 | 4.3945 | 0.2441 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | MediumRun  | 15             | 2           | 10          |     188.45 ns |     1.583 ns |     2.369 ns |  0.012 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | MediumRun  | 15             | 2           | 10          |     307.09 ns |     3.894 ns |     5.459 ns |  0.020 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | MediumRun  | 15             | 2           | 10          |      28.55 ns |     0.201 ns |     0.301 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | MediumRun  | 15             | 2           | 10          |      28.20 ns |     0.164 ns |     0.246 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | MediumRun  | 15             | 2           | 10          |     417.27 ns |     1.891 ns |     2.651 ns |  0.027 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | MediumRun  | 15             | 2           | 10          |     256.17 ns |     4.039 ns |     6.045 ns |  0.016 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
