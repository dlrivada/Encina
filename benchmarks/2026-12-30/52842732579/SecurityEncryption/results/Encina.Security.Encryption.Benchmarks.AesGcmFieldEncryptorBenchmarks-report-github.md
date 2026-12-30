```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     |  5.605 μs | 0.0181 μs | 0.0120 μs |  1.03 |    0.00 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     |  9.974 μs | 0.0702 μs | 0.0464 μs |  1.83 |    0.01 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     |  5.383 μs | 0.0170 μs | 0.0089 μs |  0.99 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     |  5.565 μs | 0.0144 μs | 0.0086 μs |  1.02 |    0.00 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     |  4.576 μs | 0.0383 μs | 0.0228 μs |  0.84 |    0.00 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     |  7.118 μs | 0.2041 μs | 0.1350 μs |  1.30 |    0.02 | 0.7935 | 0.0229 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     |  5.463 μs | 0.0282 μs | 0.0187 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
|                         |            |                |             |           |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           |  5.618 μs | 1.2300 μs | 0.0674 μs |  1.02 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 10.070 μs | 1.1676 μs | 0.0640 μs |  1.83 |    0.01 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           |  5.507 μs | 0.4612 μs | 0.0253 μs |  1.00 |    0.01 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           |  5.528 μs | 0.6290 μs | 0.0345 μs |  1.01 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | ShortRun   | 3              | 1           |  4.536 μs | 0.5006 μs | 0.0274 μs |  0.83 |    0.01 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | ShortRun   | 3              | 1           |  7.342 μs | 1.3252 μs | 0.0726 μs |  1.34 |    0.01 | 0.7935 | 0.0229 |   13288 B |       12.68 |
| EncryptString_Short     | ShortRun   | 3              | 1           |  5.492 μs | 0.3606 μs | 0.0198 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
