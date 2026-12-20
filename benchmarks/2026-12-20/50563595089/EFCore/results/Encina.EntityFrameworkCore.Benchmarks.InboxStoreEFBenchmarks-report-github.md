```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                  | Mean        | Error      | StdDev     | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |------------:|-----------:|-----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   225.89 μs |  47.256 μs |  70.731 μs |  1.03 |    0.36 |    34.2 KB |        1.08 |
| GetExpiredMessagesAsync | 2,675.46 μs | 184.390 μs | 270.277 μs | 12.26 |    2.19 | 2184.04 KB |       68.92 |
| AddAsync                |    97.50 μs |   5.568 μs |   7.985 μs |  0.45 |    0.08 |   23.42 KB |        0.74 |
| GetMessageAsync         |   223.06 μs |  23.868 μs |  33.460 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
