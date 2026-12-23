```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.683 ns |  0.0749 ns | 0.0041 ns |   0.68 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.417 ns |  4.5665 ns | 0.2503 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   805.728 ns |  9.1183 ns | 0.4998 ns |  95.78 |    2.46 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,156.460 ns | 61.0578 ns | 3.3468 ns | 137.47 |    3.55 | 0.0286 |     504 B |       12.60 |
