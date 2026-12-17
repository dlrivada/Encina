```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.678 ns |  0.3341 ns | 0.0183 ns |   0.66 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.582 ns |  1.0615 ns | 0.0582 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   781.862 ns | 10.4825 ns | 0.5746 ns |  91.10 |    0.54 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,064.325 ns | 69.0370 ns | 3.7842 ns | 124.02 |    0.82 | 0.0286 |     504 B |       12.60 |
