```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                  | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3           | 4.374 μs | 0.1035 μs | 0.0616 μs |  1.06 |    0.02 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3           | 7.770 μs | 0.2232 μs | 0.1476 μs |  1.89 |    0.04 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3           | 4.244 μs | 0.0775 μs | 0.0512 μs |  1.03 |    0.02 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3           | 4.352 μs | 0.1643 μs | 0.1087 μs |  1.06 |    0.03 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 3.428 μs | 0.1083 μs | 0.0644 μs |  0.83 |    0.02 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3           | 4.894 μs | 0.1116 μs | 0.0738 μs |  1.19 |    0.02 | 0.7935 | 0.0229 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 4.112 μs | 0.0880 μs | 0.0524 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
|                         |            |                |             |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | MediumRun  | 15             | 2           | 10          | 4.290 μs | 0.0451 μs | 0.0646 μs |  1.04 |    0.02 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | MediumRun  | 15             | 2           | 10          | 7.622 μs | 0.0947 μs | 0.1388 μs |  1.85 |    0.04 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | MediumRun  | 15             | 2           | 10          | 4.184 μs | 0.0621 μs | 0.0930 μs |  1.01 |    0.02 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | MediumRun  | 15             | 2           | 10          | 4.215 μs | 0.0617 μs | 0.0904 μs |  1.02 |    0.02 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | MediumRun  | 15             | 2           | 10          | 3.441 μs | 0.0449 μs | 0.0672 μs |  0.83 |    0.02 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | MediumRun  | 15             | 2           | 10          | 4.855 μs | 0.0427 μs | 0.0612 μs |  1.18 |    0.02 | 0.7935 | 0.0229 |   13288 B |       12.68 |
| EncryptString_Short     | MediumRun  | 15             | 2           | 10          | 4.129 μs | 0.0300 μs | 0.0439 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
