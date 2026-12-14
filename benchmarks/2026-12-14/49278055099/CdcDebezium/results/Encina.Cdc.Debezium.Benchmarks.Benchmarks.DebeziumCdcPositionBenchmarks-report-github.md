```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  9.678 ns |  0.7171 ns | 0.0393 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 68.647 ns | 15.2474 ns | 0.8358 ns |  7.09 |    0.08 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 52.609 ns |  1.2444 ns | 0.0682 ns |  5.44 |    0.02 | 0.0018 |     152 B |        6.33 |
