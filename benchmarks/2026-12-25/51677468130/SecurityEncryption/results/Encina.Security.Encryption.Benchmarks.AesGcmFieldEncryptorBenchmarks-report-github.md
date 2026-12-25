```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.34GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                  | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3           |  7.995 μs | 0.0475 μs | 0.0314 μs |  7.978 μs |  1.06 |    0.00 | 0.0610 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3           | 14.233 μs | 0.0575 μs | 0.0342 μs | 14.241 μs |  1.88 |    0.01 | 0.0610 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3           |  7.768 μs | 0.0702 μs | 0.0418 μs |  7.777 μs |  1.03 |    0.01 | 0.0305 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3           |  7.766 μs | 0.0577 μs | 0.0382 μs |  7.757 μs |  1.03 |    0.01 | 0.0610 |      - |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           |  6.582 μs | 0.0483 μs | 0.0319 μs |  6.571 μs |  0.87 |    0.00 | 0.0305 |      - |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3           | 10.043 μs | 0.0595 μs | 0.0393 μs | 10.035 μs |  1.33 |    0.01 | 0.5188 | 0.0153 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           |  7.566 μs | 0.0273 μs | 0.0181 μs |  7.563 μs |  1.00 |    0.00 | 0.0381 |      - |    1048 B |        1.00 |
|                         |            |                |             |             |           |           |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | MediumRun  | 15             | 2           | 10          |  7.845 μs | 0.0688 μs | 0.1008 μs |  7.824 μs |  1.03 |    0.02 | 0.0610 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | MediumRun  | 15             | 2           | 10          | 14.290 μs | 0.1465 μs | 0.2148 μs | 14.167 μs |  1.88 |    0.04 | 0.0610 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | MediumRun  | 15             | 2           | 10          |  7.563 μs | 0.1142 μs | 0.1674 μs |  7.688 μs |  0.99 |    0.03 | 0.0381 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | MediumRun  | 15             | 2           | 10          |  7.681 μs | 0.0855 μs | 0.1171 μs |  7.765 μs |  1.01 |    0.02 | 0.0687 |      - |    1768 B |        1.69 |
| DecryptString_Short     | MediumRun  | 15             | 2           | 10          |  6.509 μs | 0.0326 μs | 0.0477 μs |  6.491 μs |  0.85 |    0.01 | 0.0305 |      - |     912 B |        0.87 |
| EncryptString_Long      | MediumRun  | 15             | 2           | 10          |  9.972 μs | 0.0588 μs | 0.0862 μs |  9.965 μs |  1.31 |    0.02 | 0.5188 | 0.0153 |   13288 B |       12.68 |
| EncryptString_Short     | MediumRun  | 15             | 2           | 10          |  7.622 μs | 0.0776 μs | 0.1161 μs |  7.616 μs |  1.00 |    0.00 | 0.0381 |      - |    1048 B |        1.00 |
