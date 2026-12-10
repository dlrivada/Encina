```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  55.84 ns |   2.303 ns | 1.523 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 250.36 ns |   5.518 ns | 3.284 ns |  4.49 |    0.13 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 295.59 ns |   4.679 ns | 3.095 ns |  5.30 |    0.15 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 241.88 ns |   7.911 ns | 5.233 ns |  4.33 |    0.14 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 104.61 ns |   2.994 ns | 1.782 ns |  1.87 |    0.06 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  66.44 ns |   2.393 ns | 1.424 ns |  1.19 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 129.04 ns |   4.153 ns | 2.747 ns |  2.31 |    0.08 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 100.83 ns |   3.889 ns | 2.573 ns |  1.81 |    0.06 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  40.06 ns |   1.021 ns | 0.608 ns |  0.72 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  40.76 ns |   0.554 ns | 0.290 ns |  0.73 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  60.73 ns |   1.365 ns | 0.903 ns |  1.09 |    0.03 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 371.19 ns |   7.693 ns | 4.578 ns |  6.65 |    0.19 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |            |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  56.49 ns |  20.260 ns | 1.111 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 248.82 ns |  83.700 ns | 4.588 ns |  4.41 |    0.10 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 318.67 ns | 124.258 ns | 6.811 ns |  5.64 |    0.14 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 242.39 ns |  65.369 ns | 3.583 ns |  4.29 |    0.09 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 107.03 ns |  58.062 ns | 3.183 ns |  1.90 |    0.06 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  63.32 ns |  19.585 ns | 1.073 ns |  1.12 |    0.03 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 131.44 ns | 107.897 ns | 5.914 ns |  2.33 |    0.10 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 101.90 ns |  28.824 ns | 1.580 ns |  1.80 |    0.04 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  41.24 ns |  34.958 ns | 1.916 ns |  0.73 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  40.68 ns |   4.225 ns | 0.232 ns |  0.72 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  64.27 ns |  76.181 ns | 4.176 ns |  1.14 |    0.07 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 365.47 ns |  50.514 ns | 2.769 ns |  6.47 |    0.12 | 0.0229 |     384 B |        1.71 |
