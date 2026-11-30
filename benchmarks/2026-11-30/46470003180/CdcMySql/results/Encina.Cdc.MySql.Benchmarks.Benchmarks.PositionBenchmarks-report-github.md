```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.374 ns |  0.1014 ns | 0.0056 ns |   0.68 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.426 ns |  0.3377 ns | 0.0185 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 535.411 ns | 98.0716 ns | 5.3756 ns |  83.32 |    0.75 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 842.797 ns | 30.7550 ns | 1.6858 ns | 131.16 |    0.40 | 0.0296 |     504 B |       12.60 |
