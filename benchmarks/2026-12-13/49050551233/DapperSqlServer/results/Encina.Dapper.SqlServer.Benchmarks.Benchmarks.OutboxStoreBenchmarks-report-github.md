```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.64 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean       | Error       | StdDev      | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|------------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 5,240.1 μs | 1,025.62 μs | 1,403.88 μs |  1.00 |    0.00 |  17.68 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   859.4 μs |     4.80 μs |     7.03 μs |  0.17 |    0.04 |  63.97 KB |        3.62 |
