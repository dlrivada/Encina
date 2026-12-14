```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 3.092 μs | 0.6864 μs | 0.0376 μs |  0.81 |    0.01 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 8.337 μs | 0.6952 μs | 0.0381 μs |  2.18 |    0.02 | 0.1831 | 0.1678 |   3.56 KB |        3.37 |
| SetAsync                      | 3.817 μs | 0.7944 μs | 0.0435 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.775 μs | 1.3457 μs | 0.0738 μs |  0.99 |    0.02 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
