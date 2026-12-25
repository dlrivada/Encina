```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  69.87 ns |  0.902 ns | 0.597 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 319.03 ns |  3.739 ns | 2.473 ns |  4.57 |    0.05 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 374.10 ns |  4.640 ns | 3.069 ns |  5.35 |    0.06 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 305.11 ns |  2.349 ns | 1.554 ns |  4.37 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 139.97 ns |  3.001 ns | 1.985 ns |  2.00 |    0.03 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  84.19 ns |  1.298 ns | 0.859 ns |  1.21 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 171.15 ns |  1.737 ns | 1.034 ns |  2.45 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 124.35 ns |  2.397 ns | 1.586 ns |  1.78 |    0.03 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  43.60 ns |  0.442 ns | 0.292 ns |  0.62 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  51.63 ns |  0.601 ns | 0.398 ns |  0.74 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  76.06 ns |  0.674 ns | 0.446 ns |  1.09 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 424.28 ns |  2.256 ns | 1.492 ns |  6.07 |    0.05 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  71.22 ns |  7.766 ns | 0.426 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 317.55 ns | 33.928 ns | 1.860 ns |  4.46 |    0.03 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 374.38 ns | 31.859 ns | 1.746 ns |  5.26 |    0.03 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 299.56 ns | 41.340 ns | 2.266 ns |  4.21 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 135.14 ns |  5.633 ns | 0.309 ns |  1.90 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  79.82 ns | 16.922 ns | 0.928 ns |  1.12 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 167.77 ns | 27.805 ns | 1.524 ns |  2.36 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 126.32 ns | 42.375 ns | 2.323 ns |  1.77 |    0.03 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  44.43 ns |  6.960 ns | 0.381 ns |  0.62 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  50.87 ns | 16.973 ns | 0.930 ns |  0.71 |    0.01 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  79.15 ns | 15.486 ns | 0.849 ns |  1.11 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 427.85 ns |  3.350 ns | 0.184 ns |  6.01 |    0.03 | 0.0043 |     384 B |        1.71 |
