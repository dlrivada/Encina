```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.35 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  78.07 ns |  1.089 ns | 0.720 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 330.37 ns |  1.834 ns | 1.213 ns |  4.23 |    0.04 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 391.95 ns |  1.148 ns | 0.759 ns |  5.02 |    0.05 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 320.41 ns |  1.548 ns | 0.921 ns |  4.10 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 143.19 ns |  0.370 ns | 0.244 ns |  1.83 |    0.02 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  94.23 ns |  0.840 ns | 0.556 ns |  1.21 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 179.68 ns |  0.962 ns | 0.637 ns |  2.30 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 136.40 ns |  0.601 ns | 0.397 ns |  1.75 |    0.02 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  55.02 ns |  0.187 ns | 0.123 ns |  0.70 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  55.88 ns |  0.403 ns | 0.266 ns |  0.72 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  90.57 ns |  1.711 ns | 1.132 ns |  1.16 |    0.02 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 434.38 ns |  1.760 ns | 1.164 ns |  5.56 |    0.05 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  82.52 ns |  6.274 ns | 0.344 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 326.60 ns | 20.105 ns | 1.102 ns |  3.96 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 389.47 ns | 14.912 ns | 0.817 ns |  4.72 |    0.02 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 319.62 ns | 17.000 ns | 0.932 ns |  3.87 |    0.02 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 145.55 ns |  4.188 ns | 0.230 ns |  1.76 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  97.24 ns |  2.563 ns | 0.140 ns |  1.18 |    0.00 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 178.86 ns |  5.379 ns | 0.295 ns |  2.17 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 135.60 ns |  9.596 ns | 0.526 ns |  1.64 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  51.59 ns |  4.515 ns | 0.247 ns |  0.63 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  55.96 ns |  3.805 ns | 0.209 ns |  0.68 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  92.96 ns | 16.135 ns | 0.884 ns |  1.13 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 430.25 ns | 26.450 ns | 1.450 ns |  5.21 |    0.02 | 0.0043 |     384 B |        1.71 |
