```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.180 ns |   1.477 ns | 0.0810 ns |   0.60 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.004 ns |   2.594 ns | 0.1422 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 578.445 ns | 174.849 ns | 9.5841 ns |  82.62 |    1.86 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 793.289 ns |  80.284 ns | 4.4006 ns | 113.30 |    2.04 | 0.0296 |     504 B |       12.60 |
