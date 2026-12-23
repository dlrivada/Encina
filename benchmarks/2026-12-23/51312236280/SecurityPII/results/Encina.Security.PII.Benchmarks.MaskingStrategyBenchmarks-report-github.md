```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  81.15 ns |  2.324 ns | 1.537 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 366.27 ns |  4.626 ns | 3.060 ns |  4.51 |    0.09 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 426.26 ns |  5.461 ns | 3.250 ns |  5.25 |    0.10 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 348.66 ns |  6.071 ns | 4.016 ns |  4.30 |    0.09 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 154.53 ns |  2.229 ns | 1.326 ns |  1.90 |    0.04 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  92.76 ns |  3.577 ns | 2.366 ns |  1.14 |    0.03 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 198.02 ns |  2.983 ns | 1.973 ns |  2.44 |    0.05 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 148.35 ns |  2.826 ns | 1.869 ns |  1.83 |    0.04 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  51.20 ns |  1.163 ns | 0.769 ns |  0.63 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  59.43 ns |  1.231 ns | 0.814 ns |  0.73 |    0.02 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  94.25 ns |  2.918 ns | 1.930 ns |  1.16 |    0.03 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 478.50 ns |  2.342 ns | 1.225 ns |  5.90 |    0.11 | 0.0038 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  85.27 ns | 19.808 ns | 1.086 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 368.97 ns | 32.211 ns | 1.766 ns |  4.33 |    0.05 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 431.98 ns | 17.386 ns | 0.953 ns |  5.07 |    0.06 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 356.35 ns | 29.051 ns | 1.592 ns |  4.18 |    0.05 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 164.08 ns |  2.732 ns | 0.150 ns |  1.92 |    0.02 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  91.65 ns | 48.955 ns | 2.683 ns |  1.07 |    0.03 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 190.16 ns | 29.320 ns | 1.607 ns |  2.23 |    0.03 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 148.68 ns | 81.324 ns | 4.458 ns |  1.74 |    0.05 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  47.29 ns |  3.745 ns | 0.205 ns |  0.55 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  57.68 ns |  1.054 ns | 0.058 ns |  0.68 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  83.63 ns | 17.872 ns | 0.980 ns |  0.98 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 474.21 ns | 15.912 ns | 0.872 ns |  5.56 |    0.06 | 0.0043 |     384 B |        1.71 |
