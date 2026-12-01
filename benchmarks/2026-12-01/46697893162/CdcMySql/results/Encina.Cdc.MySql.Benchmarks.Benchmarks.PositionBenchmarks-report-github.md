```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.368 ns |  0.4386 ns | 0.0240 ns |   0.70 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.679 ns |  1.1049 ns | 0.0606 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   746.540 ns | 27.6868 ns | 1.5176 ns |  97.22 |    0.69 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,064.775 ns | 64.6480 ns | 3.5436 ns | 138.67 |    1.03 | 0.0286 |     504 B |       12.60 |
