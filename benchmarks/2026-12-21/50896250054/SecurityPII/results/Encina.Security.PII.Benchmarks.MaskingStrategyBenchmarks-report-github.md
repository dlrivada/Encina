```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.81GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  75.23 ns |  1.885 ns | 1.247 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 327.19 ns |  1.479 ns | 0.978 ns |  4.35 |    0.07 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 387.33 ns |  2.725 ns | 1.802 ns |  5.15 |    0.08 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 317.22 ns |  0.767 ns | 0.401 ns |  4.22 |    0.07 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 143.69 ns |  0.643 ns | 0.382 ns |  1.91 |    0.03 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  89.36 ns |  1.188 ns | 0.707 ns |  1.19 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 177.03 ns |  1.145 ns | 0.758 ns |  2.35 |    0.04 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 131.55 ns |  2.641 ns | 1.747 ns |  1.75 |    0.04 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  47.98 ns |  3.128 ns | 2.069 ns |  0.64 |    0.03 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  54.26 ns |  0.786 ns | 0.520 ns |  0.72 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  85.25 ns |  4.338 ns | 2.869 ns |  1.13 |    0.04 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 428.72 ns |  1.624 ns | 1.074 ns |  5.70 |    0.09 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  77.82 ns | 12.151 ns | 0.666 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 324.55 ns |  2.521 ns | 0.138 ns |  4.17 |    0.03 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 385.68 ns | 28.527 ns | 1.564 ns |  4.96 |    0.04 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 317.63 ns |  9.581 ns | 0.525 ns |  4.08 |    0.03 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 144.60 ns |  8.968 ns | 0.492 ns |  1.86 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  90.36 ns | 14.625 ns | 0.802 ns |  1.16 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 177.66 ns | 16.378 ns | 0.898 ns |  2.28 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 128.79 ns | 54.503 ns | 2.988 ns |  1.66 |    0.04 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  54.05 ns | 26.759 ns | 1.467 ns |  0.69 |    0.02 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  55.38 ns |  6.935 ns | 0.380 ns |  0.71 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  89.34 ns | 20.238 ns | 1.109 ns |  1.15 |    0.02 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 428.64 ns |  6.698 ns | 0.367 ns |  5.51 |    0.04 | 0.0043 |     384 B |        1.71 |
