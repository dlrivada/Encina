```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.6 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  59.21 ns |   0.201 ns |  0.120 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 275.26 ns |   7.839 ns |  5.185 ns |  4.65 |    0.08 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 344.43 ns |   5.755 ns |  3.807 ns |  5.82 |    0.06 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 268.37 ns |   6.464 ns |  4.275 ns |  4.53 |    0.07 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 112.25 ns |   2.413 ns |  1.596 ns |  1.90 |    0.03 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  66.94 ns |   0.579 ns |  0.345 ns |  1.13 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 139.79 ns |   2.359 ns |  1.404 ns |  2.36 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 110.01 ns |   1.379 ns |  0.912 ns |  1.86 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  43.74 ns |   0.831 ns |  0.550 ns |  0.74 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  43.71 ns |   0.661 ns |  0.437 ns |  0.74 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  64.19 ns |   1.553 ns |  1.027 ns |  1.08 |    0.02 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 410.88 ns |   3.999 ns |  2.645 ns |  6.94 |    0.04 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |            |           |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  60.46 ns |   7.665 ns |  0.420 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 277.47 ns |  36.662 ns |  2.010 ns |  4.59 |    0.04 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 330.92 ns |  14.435 ns |  0.791 ns |  5.47 |    0.03 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 279.59 ns | 364.481 ns | 19.978 ns |  4.62 |    0.29 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 114.40 ns |  10.455 ns |  0.573 ns |  1.89 |    0.01 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  68.29 ns |  13.519 ns |  0.741 ns |  1.13 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 145.62 ns |  18.682 ns |  1.024 ns |  2.41 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 124.42 ns |  14.034 ns |  0.769 ns |  2.06 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  44.06 ns |   0.597 ns |  0.033 ns |  0.73 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  44.51 ns |  11.206 ns |  0.614 ns |  0.74 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  62.62 ns |   7.909 ns |  0.434 ns |  1.04 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 405.41 ns |  48.111 ns |  2.637 ns |  6.71 |    0.06 | 0.0229 |     384 B |        1.71 |
