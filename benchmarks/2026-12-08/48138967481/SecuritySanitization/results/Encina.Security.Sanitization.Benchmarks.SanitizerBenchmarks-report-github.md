```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.86 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     | 10,247.24 ns |   157.804 ns | 104.377 ns | 1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 13,535.31 ns |   150.953 ns |  99.846 ns | 1.321 |    0.02 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 99,754.27 ns |   589.331 ns | 389.806 ns | 9.736 |    0.10 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |    133.21 ns |     1.155 ns |   0.764 ns | 0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |    222.21 ns |     0.962 ns |   0.572 ns | 0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |     23.59 ns |     0.394 ns |   0.261 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |     23.97 ns |     0.486 ns |   0.321 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |    291.46 ns |     1.693 ns |   1.120 ns | 0.028 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |    213.19 ns |     3.451 ns |   2.283 ns | 0.021 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
|                                   |            |                |             |              |              |            |       |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  9,832.22 ns | 2,559.870 ns | 140.315 ns | 1.000 |    0.00 | 0.1678 |      - |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           | 12,633.80 ns | 1,920.573 ns | 105.273 ns | 1.285 |    0.02 | 0.1526 |      - |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 97,785.48 ns | 8,133.730 ns | 445.837 ns | 9.947 |    0.13 | 0.8545 | 0.1221 |   76595 B |       5.325 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |    131.80 ns |    11.818 ns |   0.648 ns | 0.013 |    0.00 | 0.0021 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |    220.09 ns |     9.512 ns |   0.521 ns | 0.022 |    0.00 | 0.0029 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |     24.50 ns |    19.199 ns |   1.052 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |     22.81 ns |     3.624 ns |   0.199 ns | 0.002 |    0.00 | 0.0006 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |    296.77 ns |    17.505 ns |   0.959 ns | 0.030 |    0.00 | 0.0024 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |    210.54 ns |    50.040 ns |   2.743 ns | 0.021 |    0.00 | 0.0076 |      - |     648 B |       0.045 |
