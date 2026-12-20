```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                            | Job        | IterationCount | LaunchCount | WarmupCount | Mean          | Error        | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |------------ |--------------:|-------------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 3           |   9,977.73 ns |   214.570 ns | 141.925 ns | 1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 3           |  12,572.98 ns |   342.774 ns | 226.724 ns | 1.260 |    0.03 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 3           |  99,620.55 ns | 1,383.563 ns | 915.141 ns | 9.986 |    0.16 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     134.02 ns |     1.117 ns |   0.739 ns | 0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     | 3           |     220.76 ns |     1.251 ns |   0.828 ns | 0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     | 3           |      23.60 ns |     0.379 ns |   0.251 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     | 3           |      23.28 ns |     0.491 ns |   0.325 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     | 3           |     288.16 ns |     0.757 ns |   0.501 ns | 0.029 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     216.85 ns |     4.593 ns |   3.038 ns | 0.022 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
|                                   |            |                |             |             |               |              |            |       |         |        |        |           |             |
| SanitizeHtml_CleanInput           | MediumRun  | 15             | 2           | 10          |  10,226.00 ns |    47.892 ns |  71.683 ns | 1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | MediumRun  | 15             | 2           | 10          |  13,140.91 ns |    47.415 ns |  68.002 ns | 1.285 |    0.01 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | MediumRun  | 15             | 2           | 10          | 100,125.81 ns |   382.055 ns | 560.011 ns | 9.792 |    0.09 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | MediumRun  | 15             | 2           | 10          |     134.28 ns |     0.579 ns |   0.830 ns | 0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | MediumRun  | 15             | 2           | 10          |     220.69 ns |     0.956 ns |   1.430 ns | 0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | MediumRun  | 15             | 2           | 10          |      25.47 ns |     0.798 ns |   1.194 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | MediumRun  | 15             | 2           | 10          |      25.39 ns |     0.709 ns |   1.061 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | MediumRun  | 15             | 2           | 10          |     290.21 ns |     0.913 ns |   1.367 ns | 0.028 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | MediumRun  | 15             | 2           | 10          |     219.16 ns |     3.283 ns |   4.914 ns | 0.021 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
