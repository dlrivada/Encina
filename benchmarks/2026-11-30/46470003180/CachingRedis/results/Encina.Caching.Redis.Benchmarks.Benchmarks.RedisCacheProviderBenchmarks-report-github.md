```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.79 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|----------:|---------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   143.2 μs |   1.07 μs |  1.10 μs |  0.92 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   142.3 μs |   1.48 μs |  1.64 μs |  0.91 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   156.2 μs |   1.20 μs |  1.34 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   144.4 μs |   0.68 μs |  0.73 μs |  0.92 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   158.0 μs |   1.41 μs |  1.51 μs |  1.01 |    0.01 |    1368 B |        1.29 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   158.1 μs |   2.09 μs |  2.33 μs |  1.01 |    0.02 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   317.2 μs |   3.13 μs |  3.35 μs |  2.03 |    0.03 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |           |          |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   142.7 μs |  14.75 μs |  0.81 μs |  0.91 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   143.8 μs |   8.91 μs |  0.49 μs |  0.91 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   157.7 μs |  18.86 μs |  1.03 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   147.9 μs |  74.35 μs |  4.08 μs |  0.94 |    0.02 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   156.7 μs |  25.68 μs |  1.41 μs |  0.99 |    0.01 |    1368 B |        1.29 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   158.9 μs |  89.41 μs |  4.90 μs |  1.01 |    0.03 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   311.5 μs |  61.81 μs |  3.39 μs |  1.98 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |           |          |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   747.9 μs |  23.18 μs | 25.76 μs |     ? |       ? |    3904 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   207.1 μs |  13.22 μs | 14.70 μs |     ? |       ? |    1512 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,022.9 μs |  14.10 μs | 15.67 μs |     ? |       ? |    4344 B |           ? |
|                               |            |                 |                |             |              |             |            |           |          |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           |   733.8 μs |  80.73 μs |  4.42 μs |     ? |       ? |    3904 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   202.1 μs | 534.72 μs | 29.31 μs |     ? |       ? |    1512 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,025.6 μs | 354.63 μs | 19.44 μs |     ? |       ? |    4920 B |           ? |
