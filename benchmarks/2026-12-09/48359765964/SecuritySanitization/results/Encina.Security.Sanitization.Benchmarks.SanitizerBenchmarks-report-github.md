```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.16 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean          | Error         | StdDev     | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |--------------:|--------------:|-----------:|-------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     |  14,663.33 ns |     31.469 ns |  16.459 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     |  21,046.95 ns |     57.972 ns |  34.498 ns |  1.435 |    0.00 | 0.8240 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 179,574.84 ns |  1,089.938 ns | 720.927 ns | 12.247 |    0.05 | 4.3945 | 0.2441 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |     185.73 ns |      1.748 ns |   1.040 ns |  0.013 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |     298.89 ns |      2.653 ns |   1.755 ns |  0.020 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |      28.09 ns |      0.222 ns |   0.147 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |      28.06 ns |      0.172 ns |   0.114 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |     410.14 ns |      3.140 ns |   1.642 ns |  0.028 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |     241.14 ns |      1.343 ns |   0.799 ns |  0.016 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
|                                   |            |                |             |               |               |            |        |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  14,940.99 ns |  5,904.853 ns | 323.665 ns |  1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           |  21,134.44 ns |  1,875.160 ns | 102.784 ns |  1.415 |    0.03 | 0.8240 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 179,456.83 ns | 11,193.461 ns | 613.551 ns | 12.015 |    0.23 | 4.3945 | 0.2441 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |     188.21 ns |     24.607 ns |   1.349 ns |  0.013 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |     300.12 ns |     39.222 ns |   2.150 ns |  0.020 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |      28.32 ns |      1.134 ns |   0.062 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |      28.17 ns |      1.819 ns |   0.100 ns |  0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |     409.20 ns |      7.421 ns |   0.407 ns |  0.027 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |     246.10 ns |     11.653 ns |   0.639 ns |  0.016 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
