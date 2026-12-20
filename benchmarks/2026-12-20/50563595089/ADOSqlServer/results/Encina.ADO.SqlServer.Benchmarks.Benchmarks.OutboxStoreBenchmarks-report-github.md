```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.61 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean       | Error   | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|--------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   913.1 μs | 7.27 μs | 10.66 μs |  1.00 |    0.00 |      - |  17.59 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,182.5 μs | 5.09 μs |  7.14 μs |  1.30 |    0.02 | 5.8594 | 125.56 KB |        7.14 |
