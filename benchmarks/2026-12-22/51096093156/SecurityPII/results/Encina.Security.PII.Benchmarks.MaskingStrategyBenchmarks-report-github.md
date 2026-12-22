```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  71.35 ns |  0.879 ns | 0.523 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 335.74 ns |  5.915 ns | 3.913 ns |  4.71 |    0.06 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 401.27 ns |  7.987 ns | 5.283 ns |  5.62 |    0.08 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 328.36 ns |  6.967 ns | 4.608 ns |  4.60 |    0.07 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 137.41 ns |  1.336 ns | 0.795 ns |  1.93 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  82.93 ns |  0.350 ns | 0.231 ns |  1.16 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 168.33 ns |  1.412 ns | 0.934 ns |  2.36 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 134.53 ns |  1.162 ns | 0.608 ns |  1.89 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  49.44 ns |  0.393 ns | 0.260 ns |  0.69 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  54.89 ns |  0.393 ns | 0.234 ns |  0.77 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  76.92 ns |  1.288 ns | 0.852 ns |  1.08 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 442.66 ns |  7.107 ns | 4.701 ns |  6.20 |    0.08 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  71.31 ns | 10.162 ns | 0.557 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 332.82 ns | 20.843 ns | 1.142 ns |  4.67 |    0.03 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 399.79 ns | 74.410 ns | 4.079 ns |  5.61 |    0.06 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 327.53 ns |  4.764 ns | 0.261 ns |  4.59 |    0.03 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 138.13 ns | 27.386 ns | 1.501 ns |  1.94 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  82.86 ns |  4.124 ns | 0.226 ns |  1.16 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 159.95 ns | 23.072 ns | 1.265 ns |  2.24 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 147.42 ns |  9.407 ns | 0.516 ns |  2.07 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  49.30 ns |  1.030 ns | 0.056 ns |  0.69 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  56.80 ns | 11.486 ns | 0.630 ns |  0.80 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  78.15 ns |  9.993 ns | 0.548 ns |  1.10 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 432.63 ns | 47.759 ns | 2.618 ns |  6.07 |    0.05 | 0.0229 |     384 B |        1.71 |
