```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  77.09 ns |  0.432 ns | 0.257 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 330.98 ns |  1.842 ns | 1.219 ns |  4.29 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 391.36 ns |  2.250 ns | 1.488 ns |  5.08 |    0.02 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 323.13 ns |  2.642 ns | 1.748 ns |  4.19 |    0.03 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 145.88 ns |  1.141 ns | 0.679 ns |  1.89 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  97.01 ns |  1.226 ns | 0.811 ns |  1.26 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 177.68 ns |  0.438 ns | 0.290 ns |  2.30 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 136.44 ns |  0.363 ns | 0.240 ns |  1.77 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  55.16 ns |  0.169 ns | 0.101 ns |  0.72 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  55.71 ns |  0.216 ns | 0.143 ns |  0.72 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  88.12 ns |  5.200 ns | 3.440 ns |  1.14 |    0.04 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 430.24 ns |  1.745 ns | 1.154 ns |  5.58 |    0.02 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  77.77 ns |  3.579 ns | 0.196 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 327.55 ns | 36.689 ns | 2.011 ns |  4.21 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 386.59 ns | 23.818 ns | 1.306 ns |  4.97 |    0.02 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 318.94 ns | 13.094 ns | 0.718 ns |  4.10 |    0.01 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 145.21 ns | 16.299 ns | 0.893 ns |  1.87 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  92.42 ns | 13.859 ns | 0.760 ns |  1.19 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 175.65 ns |  3.746 ns | 0.205 ns |  2.26 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 134.70 ns |  3.131 ns | 0.172 ns |  1.73 |    0.00 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  49.43 ns |  2.279 ns | 0.125 ns |  0.64 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  55.95 ns |  3.020 ns | 0.166 ns |  0.72 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  87.99 ns | 35.880 ns | 1.967 ns |  1.13 |    0.02 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 435.48 ns | 16.075 ns | 0.881 ns |  5.60 |    0.02 | 0.0043 |     384 B |        1.71 |
