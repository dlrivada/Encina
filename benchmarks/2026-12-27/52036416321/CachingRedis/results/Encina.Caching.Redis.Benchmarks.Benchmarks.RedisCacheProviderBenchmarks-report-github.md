```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  87.53 μs |  0.750 μs |  0.834 μs |  0.87 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  90.10 μs |  0.631 μs |  0.675 μs |  0.90 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 100.40 μs |  0.873 μs |  0.970 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  92.30 μs |  0.771 μs |  0.856 μs |  0.92 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  96.55 μs |  0.593 μs |  0.659 μs |  0.96 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  99.37 μs |  0.623 μs |  0.692 μs |  0.99 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 201.11 μs |  1.115 μs |  1.239 μs |  2.00 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| ExistsAsync_False             | MediumRun  | Default         | 15             | 2           | 16           | 10          |  88.27 μs |  0.783 μs |  1.172 μs |  0.90 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | MediumRun  | Default         | 15             | 2           | 16           | 10          |  91.93 μs |  1.337 μs |  2.001 μs |  0.94 |    0.02 |     528 B |        0.50 |
| GetAsync_CacheHit             | MediumRun  | Default         | 15             | 2           | 16           | 10          |  97.86 μs |  0.460 μs |  0.660 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | MediumRun  | Default         | 15             | 2           | 16           | 10          |  90.63 μs |  1.400 μs |  2.095 μs |  0.93 |    0.02 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | MediumRun  | Default         | 15             | 2           | 16           | 10          |  97.01 μs |  0.348 μs |  0.521 μs |  0.99 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | MediumRun  | Default         | 15             | 2           | 16           | 10          |  96.92 μs |  0.392 μs |  0.574 μs |  0.99 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | MediumRun  | Default         | 15             | 2           | 16           | 10          | 196.43 μs |  1.148 μs |  1.719 μs |  2.01 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 630.84 μs | 39.864 μs | 44.308 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 218.85 μs | 27.556 μs | 30.628 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 783.64 μs | 35.931 μs | 39.937 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | MediumRun  | 1               | 15             | 2           | 1            | 10          | 614.49 μs | 35.118 μs | 51.476 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | MediumRun  | 1               | 15             | 2           | 1            | 10          | 209.16 μs | 21.510 μs | 32.194 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | MediumRun  | 1               | 15             | 2           | 1            | 10          | 784.40 μs | 44.102 μs | 66.011 μs |     ? |       ? |    3848 B |           ? |
