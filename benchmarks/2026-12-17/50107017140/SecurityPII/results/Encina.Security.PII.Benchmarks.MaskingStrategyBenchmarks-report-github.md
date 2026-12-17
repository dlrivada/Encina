```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  55.33 ns |   2.584 ns |  1.709 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 252.24 ns |   6.413 ns |  3.816 ns |  4.56 |    0.15 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 301.23 ns |   7.747 ns |  5.124 ns |  5.45 |    0.18 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 243.75 ns |   9.775 ns |  5.817 ns |  4.41 |    0.16 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 100.49 ns |   2.496 ns |  1.486 ns |  1.82 |    0.06 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  58.71 ns |   1.811 ns |  1.198 ns |  1.06 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 124.80 ns |   4.192 ns |  2.773 ns |  2.26 |    0.08 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     |  96.43 ns |   1.241 ns |  0.649 ns |  1.74 |    0.05 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  39.84 ns |   0.539 ns |  0.321 ns |  0.72 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  41.01 ns |   0.603 ns |  0.359 ns |  0.74 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  57.48 ns |   2.389 ns |  1.580 ns |  1.04 |    0.04 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 360.06 ns |  12.358 ns |  7.354 ns |  6.51 |    0.23 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |            |           |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  52.19 ns |  12.553 ns |  0.688 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 252.70 ns |  58.134 ns |  3.187 ns |  4.84 |    0.08 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 293.55 ns |  83.838 ns |  4.595 ns |  5.63 |    0.10 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 247.76 ns | 220.415 ns | 12.082 ns |  4.75 |    0.21 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 102.69 ns |  41.979 ns |  2.301 ns |  1.97 |    0.04 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  62.59 ns |  35.883 ns |  1.967 ns |  1.20 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 124.65 ns |  32.881 ns |  1.802 ns |  2.39 |    0.04 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           |  99.55 ns |  36.885 ns |  2.022 ns |  1.91 |    0.04 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  38.23 ns |   3.576 ns |  0.196 ns |  0.73 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  38.45 ns |  20.032 ns |  1.098 ns |  0.74 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  60.57 ns |  52.195 ns |  2.861 ns |  1.16 |    0.05 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 355.59 ns |  79.896 ns |  4.379 ns |  6.81 |    0.11 | 0.0229 |     384 B |        1.71 |
