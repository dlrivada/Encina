```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error        | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|-------------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  95.72 μs |     1.172 μs |  1.350 μs |  0.87 |    0.02 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 105.75 μs |     3.361 μs |  3.870 μs |  0.96 |    0.04 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 110.04 μs |     1.634 μs |  1.816 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  99.90 μs |     1.363 μs |  1.515 μs |  0.91 |    0.02 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 102.42 μs |     0.802 μs |  0.858 μs |  0.93 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 103.32 μs |     1.407 μs |  1.564 μs |  0.94 |    0.02 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 224.43 μs |     2.876 μs |  3.197 μs |  2.04 |    0.04 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |              |           |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |  94.66 μs |    18.107 μs |  0.993 μs |  0.85 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |  97.37 μs |    21.370 μs |  1.171 μs |  0.87 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           | 111.94 μs |     7.268 μs |  0.398 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |  98.81 μs |    12.274 μs |  0.673 μs |  0.88 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           | 102.30 μs |     2.775 μs |  0.152 μs |  0.91 |    0.00 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           | 111.99 μs |    26.385 μs |  1.446 μs |  1.00 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           | 207.42 μs |    18.886 μs |  1.035 μs |  1.85 |    0.01 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |              |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 540.89 μs |    28.658 μs | 30.664 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 154.25 μs |    12.208 μs | 14.058 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 719.78 μs |    27.938 μs | 29.893 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |              |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 571.77 μs | 1,057.558 μs | 57.968 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           | 163.30 μs |   158.581 μs |  8.692 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 776.39 μs | 1,681.990 μs | 92.196 μs |     ? |       ? |    3848 B |           ? |
