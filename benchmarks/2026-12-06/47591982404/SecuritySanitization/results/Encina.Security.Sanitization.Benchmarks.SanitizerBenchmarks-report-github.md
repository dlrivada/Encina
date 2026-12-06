```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.12 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                            | Job        | IterationCount | LaunchCount | WarmupCount | Mean          | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |------------ |--------------:|-------------:|-----------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 3           |  16,163.96 ns |   152.743 ns | 101.030 ns |  1.000 |    0.00 | 0.5493 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 3           |  21,597.40 ns |   177.512 ns | 117.413 ns |  1.336 |    0.01 | 0.5493 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 3           | 161,934.89 ns | 1,201.180 ns | 628.240 ns | 10.019 |    0.07 | 2.9297 | 0.2441 |   76590 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     178.18 ns |     0.466 ns |   0.244 ns |  0.011 |    0.00 | 0.0076 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     | 3           |     292.28 ns |     2.286 ns |   1.512 ns |  0.018 |    0.00 | 0.0095 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     | 3           |      30.31 ns |     0.103 ns |   0.054 ns |  0.002 |    0.00 | 0.0019 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     | 3           |      30.48 ns |     0.345 ns |   0.228 ns |  0.002 |    0.00 | 0.0019 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     | 3           |     399.91 ns |     2.150 ns |   1.280 ns |  0.025 |    0.00 | 0.0081 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     282.98 ns |     3.053 ns |   1.817 ns |  0.018 |    0.00 | 0.0257 |      - |     648 B |       0.045 |
|                                   |            |                |             |             |               |              |            |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | MediumRun  | 15             | 2           | 10          |  16,043.79 ns |    82.716 ns | 121.245 ns |  1.000 |    0.00 | 0.5493 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | MediumRun  | 15             | 2           | 10          |  21,584.54 ns |    78.143 ns | 114.540 ns |  1.345 |    0.01 | 0.5493 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | MediumRun  | 15             | 2           | 10          | 161,131.17 ns |   587.134 ns | 823.080 ns | 10.044 |    0.09 | 2.9297 | 0.2441 |   76590 B |       5.325 |
| SanitizeForSql_SimpleInput        | MediumRun  | 15             | 2           | 10          |     176.68 ns |     0.970 ns |   1.422 ns |  0.011 |    0.00 | 0.0076 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | MediumRun  | 15             | 2           | 10          |     291.73 ns |     0.638 ns |   0.915 ns |  0.018 |    0.00 | 0.0095 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | MediumRun  | 15             | 2           | 10          |      30.83 ns |     0.191 ns |   0.286 ns |  0.002 |    0.00 | 0.0019 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | MediumRun  | 15             | 2           | 10          |      30.62 ns |     0.238 ns |   0.341 ns |  0.002 |    0.00 | 0.0019 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | MediumRun  | 15             | 2           | 10          |     402.76 ns |     1.721 ns |   2.522 ns |  0.025 |    0.00 | 0.0081 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | MediumRun  | 15             | 2           | 10          |     286.07 ns |     1.349 ns |   2.020 ns |  0.018 |    0.00 | 0.0257 |      - |     648 B |       0.045 |
