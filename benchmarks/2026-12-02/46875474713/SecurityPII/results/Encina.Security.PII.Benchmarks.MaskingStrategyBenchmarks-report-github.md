```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  71.64 ns |  0.782 ns | 0.517 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 353.97 ns |  4.568 ns | 2.718 ns |  4.94 |    0.05 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 436.09 ns |  7.836 ns | 5.183 ns |  6.09 |    0.08 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 335.99 ns |  4.757 ns | 3.146 ns |  4.69 |    0.05 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 139.80 ns |  1.492 ns | 0.888 ns |  1.95 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  89.35 ns |  1.357 ns | 0.898 ns |  1.25 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 176.86 ns |  1.987 ns | 1.314 ns |  2.47 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 136.91 ns |  1.322 ns | 0.874 ns |  1.91 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  49.78 ns |  0.293 ns | 0.174 ns |  0.69 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  58.28 ns |  0.298 ns | 0.197 ns |  0.81 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  78.94 ns |  1.314 ns | 0.782 ns |  1.10 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 451.26 ns |  2.680 ns | 1.595 ns |  6.30 |    0.05 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  72.20 ns |  0.455 ns | 0.025 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 341.06 ns | 46.136 ns | 2.529 ns |  4.72 |    0.03 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 424.30 ns | 25.818 ns | 1.415 ns |  5.88 |    0.02 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 336.43 ns | 44.490 ns | 2.439 ns |  4.66 |    0.03 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 139.35 ns |  6.005 ns | 0.329 ns |  1.93 |    0.00 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  89.92 ns | 33.740 ns | 1.849 ns |  1.25 |    0.02 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 178.20 ns | 25.173 ns | 1.380 ns |  2.47 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 139.97 ns | 24.287 ns | 1.331 ns |  1.94 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  51.14 ns |  3.266 ns | 0.179 ns |  0.71 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  55.93 ns |  5.628 ns | 0.309 ns |  0.77 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  80.76 ns | 13.185 ns | 0.723 ns |  1.12 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 451.94 ns | 30.344 ns | 1.663 ns |  6.26 |    0.02 | 0.0229 |     384 B |        1.71 |
