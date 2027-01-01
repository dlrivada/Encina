```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     |  7.542 μs | 0.0485 μs | 0.0254 μs |  1.03 |    0.02 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 13.650 μs | 0.1283 μs | 0.0764 μs |  1.87 |    0.03 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     |  7.289 μs | 0.0327 μs | 0.0195 μs |  1.00 |    0.02 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     |  7.577 μs | 0.1784 μs | 0.1180 μs |  1.04 |    0.02 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     |  6.229 μs | 0.1915 μs | 0.1267 μs |  0.85 |    0.02 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 10.350 μs | 0.1993 μs | 0.1042 μs |  1.41 |    0.03 | 0.7935 | 0.0153 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     |  7.320 μs | 0.2098 μs | 0.1388 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
|                         |            |                |             |           |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           |  8.041 μs | 2.5675 μs | 0.1407 μs |  1.08 |    0.02 | 0.0916 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 14.260 μs | 2.4803 μs | 0.1360 μs |  1.92 |    0.03 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           |  7.351 μs | 6.6272 μs | 0.3633 μs |  0.99 |    0.04 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           |  7.506 μs | 0.6398 μs | 0.0351 μs |  1.01 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | ShortRun   | 3              | 1           |  6.091 μs | 4.3982 μs | 0.2411 μs |  0.82 |    0.03 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 10.141 μs | 2.1766 μs | 0.1193 μs |  1.37 |    0.02 | 0.7935 | 0.0153 |   13288 B |       12.68 |
| EncryptString_Short     | ShortRun   | 3              | 1           |  7.427 μs | 2.2124 μs | 0.1213 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
