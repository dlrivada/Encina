```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.52 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  84.20 ns |  1.442 ns | 0.954 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 331.74 ns |  1.641 ns | 0.858 ns |  3.94 |    0.04 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 389.06 ns |  0.967 ns | 0.576 ns |  4.62 |    0.05 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 319.30 ns |  0.463 ns | 0.242 ns |  3.79 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 143.80 ns |  0.527 ns | 0.349 ns |  1.71 |    0.02 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  92.87 ns |  1.516 ns | 1.003 ns |  1.10 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 175.76 ns |  0.537 ns | 0.356 ns |  2.09 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 134.08 ns |  0.302 ns | 0.199 ns |  1.59 |    0.02 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  53.48 ns |  1.204 ns | 0.796 ns |  0.64 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  53.76 ns |  1.298 ns | 0.858 ns |  0.64 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  77.42 ns |  4.508 ns | 2.982 ns |  0.92 |    0.04 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 423.82 ns |  2.419 ns | 1.600 ns |  5.03 |    0.06 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  73.18 ns |  6.558 ns | 0.359 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 322.66 ns |  6.585 ns | 0.361 ns |  4.41 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 380.89 ns | 13.527 ns | 0.741 ns |  5.20 |    0.02 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 314.58 ns | 26.451 ns | 1.450 ns |  4.30 |    0.03 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 141.79 ns |  7.493 ns | 0.411 ns |  1.94 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  87.31 ns | 20.584 ns | 1.128 ns |  1.19 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 173.79 ns | 11.995 ns | 0.658 ns |  2.37 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 132.73 ns | 13.958 ns | 0.765 ns |  1.81 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  48.54 ns |  4.754 ns | 0.261 ns |  0.66 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  54.27 ns |  5.953 ns | 0.326 ns |  0.74 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  81.47 ns | 23.763 ns | 1.303 ns |  1.11 |    0.02 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 427.65 ns | 19.363 ns | 1.061 ns |  5.84 |    0.03 | 0.0043 |     384 B |        1.71 |
