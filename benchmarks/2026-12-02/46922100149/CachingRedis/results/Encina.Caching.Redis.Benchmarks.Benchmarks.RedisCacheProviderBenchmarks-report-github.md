```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|----------:|---------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   136.0 μs |   0.83 μs |  0.95 μs |  0.94 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   137.0 μs |   0.72 μs |  0.77 μs |  0.94 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   145.4 μs |   0.72 μs |  0.74 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   138.3 μs |   0.99 μs |  1.10 μs |  0.95 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   149.9 μs |   0.42 μs |  0.43 μs |  1.03 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   147.6 μs |   0.69 μs |  0.77 μs |  1.02 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   300.7 μs |   3.00 μs |  3.33 μs |  2.07 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |           |          |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   136.6 μs |   8.27 μs |  0.45 μs |  0.92 |    0.00 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   136.6 μs |  20.49 μs |  1.12 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   148.1 μs |  12.26 μs |  0.67 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   138.0 μs |   9.94 μs |  0.55 μs |  0.93 |    0.00 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   148.7 μs |   8.40 μs |  0.46 μs |  1.00 |    0.00 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   150.9 μs |  78.12 μs |  4.28 μs |  1.02 |    0.03 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   298.3 μs |  10.66 μs |  0.58 μs |  2.01 |    0.01 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |           |          |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   738.9 μs |  30.12 μs | 32.23 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   215.3 μs |  15.89 μs | 17.66 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   988.6 μs |  37.10 μs | 41.24 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |            |           |          |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           |   703.7 μs | 943.98 μs | 51.74 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   241.0 μs | 488.21 μs | 26.76 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,004.6 μs | 557.14 μs | 30.54 μs |     ? |       ? |    3848 B |           ? |
