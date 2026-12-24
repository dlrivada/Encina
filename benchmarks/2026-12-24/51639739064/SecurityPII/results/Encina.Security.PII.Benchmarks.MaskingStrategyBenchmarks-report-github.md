```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 104.27 ns |  1.781 ns | 1.060 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 435.79 ns |  3.154 ns | 1.877 ns |  4.18 |    0.04 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 509.60 ns |  4.878 ns | 2.903 ns |  4.89 |    0.05 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 428.19 ns |  7.631 ns | 5.047 ns |  4.11 |    0.06 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 185.81 ns |  2.928 ns | 1.936 ns |  1.78 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 128.84 ns |  2.851 ns | 1.886 ns |  1.24 |    0.02 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 230.40 ns |  4.320 ns | 2.857 ns |  2.21 |    0.03 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 183.70 ns |  1.546 ns | 0.920 ns |  1.76 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  62.20 ns |  1.559 ns | 1.031 ns |  0.60 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  73.68 ns |  1.479 ns | 0.978 ns |  0.71 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 105.54 ns |  1.695 ns | 1.121 ns |  1.01 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 602.06 ns |  3.528 ns | 2.099 ns |  5.77 |    0.06 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           | 112.21 ns |  3.999 ns | 0.219 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 440.30 ns | 41.135 ns | 2.255 ns |  3.92 |    0.02 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 522.84 ns | 32.166 ns | 1.763 ns |  4.66 |    0.02 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 425.91 ns | 73.993 ns | 4.056 ns |  3.80 |    0.03 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 195.82 ns | 25.664 ns | 1.407 ns |  1.75 |    0.01 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           | 132.48 ns | 14.483 ns | 0.794 ns |  1.18 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 225.29 ns | 55.949 ns | 3.067 ns |  2.01 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 190.19 ns | 20.158 ns | 1.105 ns |  1.69 |    0.01 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  65.96 ns |  8.046 ns | 0.441 ns |  0.59 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  79.77 ns | 19.356 ns | 1.061 ns |  0.71 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           | 115.78 ns | 40.586 ns | 2.225 ns |  1.03 |    0.02 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 627.97 ns | 78.936 ns | 4.327 ns |  5.60 |    0.03 | 0.0229 |     384 B |        1.71 |
