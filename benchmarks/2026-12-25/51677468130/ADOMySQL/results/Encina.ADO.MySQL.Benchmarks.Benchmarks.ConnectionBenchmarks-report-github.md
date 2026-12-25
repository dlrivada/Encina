```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.74 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|----------:|------------:|
| OpenAndClose | 401.5 μs | 2.38 μs | 3.56 μs |  1.00 |   1.53 KB |        1.00 |
