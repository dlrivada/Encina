```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.32GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.486 μs | 0.0196 μs | 0.0274 μs |  0.69 |    0.04 | 0.0648 |      - |   1.11 KB |        1.07 |
| RemoveByTagAsync              | 8.316 μs | 0.2730 μs | 0.3916 μs |  2.32 |    0.17 | 0.1450 | 0.1373 |   2.39 KB |        2.30 |
| SetAsync                      | 3.600 μs | 0.1488 μs | 0.2037 μs |  1.00 |    0.08 | 0.0610 | 0.0534 |   1.04 KB |        1.00 |
| SetWithSlidingExpirationAsync | 3.897 μs | 0.2326 μs | 0.3336 μs |  1.09 |    0.11 | 0.0610 | 0.0572 |   1.05 KB |        1.01 |
