```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                            | Job        | IterationCount | LaunchCount | Mean         | Error        | StdDev       | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------------------------- |----------- |--------------- |------------ |-------------:|-------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| SanitizeHtml_CleanInput           | Job-YFEFPZ | 10             | Default     |  8,502.83 ns |   239.245 ns |   158.246 ns | 1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | Job-YFEFPZ | 10             | Default     | 11,014.00 ns |   348.729 ns |   230.663 ns | 1.296 |    0.03 | 0.8240 | 0.0153 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | Job-YFEFPZ | 10             | Default     | 81,656.45 ns | 2,000.392 ns | 1,323.136 ns | 9.607 |    0.23 | 4.5166 | 0.3662 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | Job-YFEFPZ | 10             | Default     |    116.22 ns |     3.914 ns |     2.589 ns | 0.014 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | Job-YFEFPZ | 10             | Default     |    205.02 ns |    10.154 ns |     6.717 ns | 0.024 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | Job-YFEFPZ | 10             | Default     |     17.32 ns |     1.066 ns |     0.705 ns | 0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | Job-YFEFPZ | 10             | Default     |     17.04 ns |     0.342 ns |     0.226 ns | 0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | Job-YFEFPZ | 10             | Default     |    253.59 ns |     4.109 ns |     2.718 ns | 0.030 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | Job-YFEFPZ | 10             | Default     |    190.08 ns |    20.216 ns |    13.372 ns | 0.022 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
|                                   |            |                |             |              |              |              |       |         |        |        |           |             |
| SanitizeHtml_CleanInput           | ShortRun   | 3              | 1           |  8,369.06 ns | 3,638.540 ns |   199.441 ns | 1.000 |    0.00 | 0.8545 | 0.0305 |   14384 B |       1.000 |
| SanitizeHtml_MaliciousInput       | ShortRun   | 3              | 1           | 10,963.75 ns | 6,838.508 ns |   374.842 ns | 1.311 |    0.05 | 0.8240 | 0.0153 |   13824 B |       0.961 |
| SanitizeHtml_ComplexDocument      | ShortRun   | 3              | 1           | 76,831.98 ns | 9,183.268 ns |   503.366 ns | 9.184 |    0.19 | 4.5166 | 0.3662 |   76584 B |       5.324 |
| SanitizeForSql_SimpleInput        | ShortRun   | 3              | 1           |    119.65 ns |    86.091 ns |     4.719 ns | 0.014 |    0.00 | 0.0114 |      - |     192 B |       0.013 |
| SanitizeForSql_InjectionAttempt   | ShortRun   | 3              | 1           |    193.79 ns |    48.770 ns |     2.673 ns | 0.023 |    0.00 | 0.0148 |      - |     248 B |       0.017 |
| SanitizeForShell_SimpleInput      | ShortRun   | 3              | 1           |     17.27 ns |     4.606 ns |     0.252 ns | 0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForShell_InjectionAttempt | ShortRun   | 3              | 1           |     16.10 ns |     8.143 ns |     0.446 ns | 0.002 |    0.00 | 0.0029 |      - |      48 B |       0.003 |
| SanitizeForJson_SimpleInput       | ShortRun   | 3              | 1           |    239.64 ns |    49.299 ns |     2.702 ns | 0.029 |    0.00 | 0.0124 |      - |     208 B |       0.014 |
| SanitizeForXml_SimpleInput        | ShortRun   | 3              | 1           |    165.65 ns |    86.838 ns |     4.760 ns | 0.020 |    0.00 | 0.0386 |      - |     648 B |       0.045 |
