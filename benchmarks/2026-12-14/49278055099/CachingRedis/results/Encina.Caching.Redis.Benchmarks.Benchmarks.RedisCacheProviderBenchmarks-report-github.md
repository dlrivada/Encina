```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean     | Error       | StdDev    | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |---------:|------------:|----------:|---------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 136.6 μs |     1.48 μs |   1.65 μs | 136.5 μs |  0.93 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 135.8 μs |     1.11 μs |   1.14 μs | 135.5 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 147.5 μs |     0.69 μs |   0.76 μs | 147.4 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 139.4 μs |     0.74 μs |   0.76 μs | 139.4 μs |  0.95 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 148.4 μs |     0.80 μs |   0.83 μs | 148.6 μs |  1.01 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 147.1 μs |     1.23 μs |   1.32 μs | 147.1 μs |  1.00 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 294.6 μs |     1.69 μs |   1.87 μs | 294.9 μs |  2.00 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |          |             |           |          |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           | 135.9 μs |    20.80 μs |   1.14 μs | 136.1 μs |  0.93 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           | 135.2 μs |    25.72 μs |   1.41 μs | 134.5 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           | 146.6 μs |     9.64 μs |   0.53 μs | 146.9 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           | 139.9 μs |    27.32 μs |   1.50 μs | 139.4 μs |  0.95 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           | 150.6 μs |    71.94 μs |   3.94 μs | 149.4 μs |  1.03 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           | 149.6 μs |    40.03 μs |   2.19 μs | 150.3 μs |  1.02 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           | 307.8 μs |   262.57 μs |  14.39 μs | 301.4 μs |  2.10 |    0.09 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |          |             |           |          |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 733.2 μs |    33.40 μs |  35.74 μs | 735.5 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 211.2 μs |    21.74 μs |  21.36 μs | 209.8 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 974.8 μs |    20.59 μs |  22.89 μs | 975.3 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |          |             |           |          |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 812.6 μs | 1,849.84 μs | 101.40 μs | 778.8 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           | 303.0 μs | 2,903.43 μs | 159.15 μs | 219.8 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 978.3 μs |   232.27 μs |  12.73 μs | 981.0 μs |     ? |       ? |    4176 B |           ? |
