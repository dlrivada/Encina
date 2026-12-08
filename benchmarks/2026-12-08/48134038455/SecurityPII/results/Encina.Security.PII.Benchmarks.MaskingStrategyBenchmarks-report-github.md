```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 12.32 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  80.34 ns |  0.526 ns | 0.348 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 333.02 ns |  1.660 ns | 1.098 ns |  4.15 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 402.99 ns |  1.124 ns | 0.743 ns |  5.02 |    0.02 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 321.56 ns |  1.619 ns | 0.964 ns |  4.00 |    0.02 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 147.28 ns |  0.336 ns | 0.222 ns |  1.83 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  92.77 ns |  0.588 ns | 0.350 ns |  1.15 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 184.67 ns |  0.818 ns | 0.541 ns |  2.30 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 143.73 ns |  0.473 ns | 0.281 ns |  1.79 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  52.72 ns |  0.527 ns | 0.349 ns |  0.66 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  55.18 ns |  0.285 ns | 0.189 ns |  0.69 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  92.18 ns |  0.467 ns | 0.309 ns |  1.15 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 441.07 ns |  1.759 ns | 1.047 ns |  5.49 |    0.03 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  79.27 ns |  3.904 ns | 0.214 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 332.61 ns | 12.079 ns | 0.662 ns |  4.20 |    0.01 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 394.34 ns |  6.299 ns | 0.345 ns |  4.97 |    0.01 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 322.74 ns |  6.418 ns | 0.352 ns |  4.07 |    0.01 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 146.05 ns |  3.034 ns | 0.166 ns |  1.84 |    0.00 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  90.44 ns | 10.028 ns | 0.550 ns |  1.14 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 181.51 ns |  2.506 ns | 0.137 ns |  2.29 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 143.63 ns | 14.938 ns | 0.819 ns |  1.81 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  54.98 ns |  0.048 ns | 0.003 ns |  0.69 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  54.70 ns |  5.319 ns | 0.292 ns |  0.69 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  91.19 ns |  7.079 ns | 0.388 ns |  1.15 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 441.51 ns | 29.261 ns | 1.604 ns |  5.57 |    0.02 | 0.0043 |     384 B |        1.71 |
