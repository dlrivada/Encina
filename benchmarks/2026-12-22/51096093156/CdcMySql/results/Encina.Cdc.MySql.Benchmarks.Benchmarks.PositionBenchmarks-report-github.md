```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.154 ns |  0.4173 ns | 0.0229 ns |   0.62 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.733 ns |  0.5417 ns | 0.0297 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 563.826 ns | 69.0909 ns | 3.7871 ns |  83.75 |    0.58 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 784.855 ns | 62.6825 ns | 3.4358 ns | 116.58 |    0.63 | 0.0296 |     504 B |       12.60 |
