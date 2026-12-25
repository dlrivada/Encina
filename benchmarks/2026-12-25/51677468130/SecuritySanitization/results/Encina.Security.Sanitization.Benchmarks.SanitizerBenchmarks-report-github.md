```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                            | Job        | IterationCount | LaunchCount | WarmupCount | Mean          | Error      | StdDev     | Median        | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |------------ |--------------:|-----------:|-----------:|--------------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 3           |  15,278.59 ns | 126.817 ns |  75.466 ns |  15,272.60 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 3           |  21,514.57 ns | 450.012 ns | 267.795 ns |  21,427.97 ns |  1.408 |    0.02 | 0.8240 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 3           | 177,717.86 ns | 884.563 ns | 585.084 ns | 177,632.50 ns | 11.632 |    0.07 | 4.3945 | 0.2441 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     184.81 ns |   2.495 ns |   1.650 ns |     184.50 ns |  0.012 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     | 3           |     297.65 ns |   0.647 ns |   0.339 ns |     297.63 ns |  0.019 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     | 3           |      28.01 ns |   0.176 ns |   0.117 ns |      28.00 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     | 3           |      27.79 ns |   0.199 ns |   0.132 ns |      27.77 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     | 3           |     423.26 ns |   4.176 ns |   2.485 ns |     423.13 ns |  0.028 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     | 3           |     246.97 ns |   9.310 ns |   6.158 ns |     246.48 ns |  0.016 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
|                                   |            |                |             |             |               |            |            |               |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | MediumRun  | 15             | 2           | 10          |  14,909.37 ns |  37.482 ns |  53.755 ns |  14,891.27 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | MediumRun  | 15             | 2           | 10          |  21,115.79 ns | 160.379 ns | 240.048 ns |  21,129.10 ns |  1.416 |    0.02 | 0.8240 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | MediumRun  | 15             | 2           | 10          | 179,901.10 ns | 528.732 ns | 775.008 ns | 179,767.70 ns | 12.066 |    0.07 | 4.3945 | 0.2441 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | MediumRun  | 15             | 2           | 10          |     185.92 ns |   0.798 ns |   1.119 ns |     185.98 ns |  0.012 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | MediumRun  | 15             | 2           | 10          |     301.14 ns |   1.736 ns |   2.376 ns |     301.73 ns |  0.020 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | MediumRun  | 15             | 2           | 10          |      27.96 ns |   0.173 ns |   0.253 ns |      28.01 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | MediumRun  | 15             | 2           | 10          |      28.37 ns |   0.207 ns |   0.309 ns |      28.48 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | MediumRun  | 15             | 2           | 10          |     413.72 ns |   1.479 ns |   2.214 ns |     413.94 ns |  0.028 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | MediumRun  | 15             | 2           | 10          |     252.50 ns |   3.525 ns |   5.056 ns |     255.68 ns |  0.017 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
