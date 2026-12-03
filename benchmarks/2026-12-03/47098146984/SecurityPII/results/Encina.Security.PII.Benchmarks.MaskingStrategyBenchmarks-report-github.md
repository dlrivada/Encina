```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  52.12 ns |   3.186 ns |  2.108 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 239.34 ns |   5.877 ns |  3.887 ns |  4.60 |    0.19 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 292.69 ns |  12.623 ns |  8.350 ns |  5.62 |    0.27 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 228.29 ns |  13.141 ns |  7.820 ns |  4.39 |    0.22 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     |  99.81 ns |   6.135 ns |  3.209 ns |  1.92 |    0.09 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  56.64 ns |   1.761 ns |  1.165 ns |  1.09 |    0.05 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 119.07 ns |   3.033 ns |  1.805 ns |  2.29 |    0.09 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     |  94.28 ns |   1.947 ns |  1.288 ns |  1.81 |    0.07 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  36.54 ns |   0.773 ns |  0.460 ns |  0.70 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  36.73 ns |   1.019 ns |  0.674 ns |  0.71 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  53.40 ns |   2.378 ns |  1.573 ns |  1.03 |    0.05 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 343.73 ns |   6.843 ns |  3.579 ns |  6.61 |    0.26 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |            |           |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  50.86 ns |  41.325 ns |  2.265 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 242.64 ns | 153.497 ns |  8.414 ns |  4.78 |    0.23 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 294.46 ns |  89.521 ns |  4.907 ns |  5.80 |    0.23 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 250.58 ns | 252.021 ns | 13.814 ns |  4.93 |    0.30 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 100.02 ns |  46.108 ns |  2.527 ns |  1.97 |    0.09 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  57.90 ns |  11.473 ns |  0.629 ns |  1.14 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 122.09 ns |  14.337 ns |  0.786 ns |  2.40 |    0.09 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           |  94.08 ns |  45.478 ns |  2.493 ns |  1.85 |    0.08 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  36.38 ns |  10.627 ns |  0.583 ns |  0.72 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  37.16 ns |   2.955 ns |  0.162 ns |  0.73 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  54.68 ns |   9.964 ns |  0.546 ns |  1.08 |    0.04 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 360.42 ns | 341.875 ns | 18.739 ns |  7.10 |    0.42 | 0.0229 |     384 B |        1.71 |
