```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.336 μs | 1.2528 μs | 0.0687 μs |  0.71 |    0.02 | 0.0687 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 7.991 μs | 0.8368 μs | 0.0459 μs |  2.43 |    0.03 | 0.1450 | 0.1373 |   2.39 KB |        2.27 |
| SetAsync                      | 3.289 μs | 0.7908 μs | 0.0433 μs |  1.00 |    0.00 | 0.0610 | 0.0572 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.335 μs | 1.7261 μs | 0.0946 μs |  1.01 |    0.03 | 0.0648 | 0.0610 |   1.06 KB |        1.01 |
