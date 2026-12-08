```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error        | StdDev     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|-------------:|-----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  90.57 μs |     0.705 μs |   0.812 μs |  0.90 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  90.18 μs |     0.756 μs |   0.809 μs |  0.89 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 100.80 μs |     0.795 μs |   0.884 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  94.10 μs |     0.725 μs |   0.805 μs |  0.93 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 100.74 μs |     0.766 μs |   0.820 μs |  1.00 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 100.05 μs |     0.910 μs |   1.012 μs |  0.99 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 199.62 μs |     1.749 μs |   1.944 μs |  1.98 |    0.03 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |              |            |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |  91.67 μs |    31.231 μs |   1.712 μs |  0.92 |    0.02 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |  90.81 μs |    10.450 μs |   0.573 μs |  0.91 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |  99.88 μs |    16.346 μs |   0.896 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |  90.12 μs |     0.477 μs |   0.026 μs |  0.90 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |  99.61 μs |     3.448 μs |   0.189 μs |  1.00 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           | 100.21 μs |    30.382 μs |   1.665 μs |  1.00 |    0.02 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           | 204.05 μs |    14.264 μs |   0.782 μs |  2.04 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |              |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 639.67 μs |    51.117 μs |  56.816 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 223.49 μs |    24.389 μs |  28.086 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 800.62 μs |    60.762 μs |  69.974 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |              |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 721.37 μs | 4,480.227 μs | 245.576 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           | 167.61 μs |   658.154 μs |  36.076 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 812.42 μs | 2,087.677 μs | 114.433 μs |     ? |       ? |    4176 B |           ? |
