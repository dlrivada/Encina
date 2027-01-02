```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.374 ns |  1.941 ns | 0.1064 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 43.507 ns | 18.264 ns | 1.0011 ns |  5.90 |    0.14 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 39.305 ns |  6.262 ns | 0.3433 ns |  5.33 |    0.08 | 0.0018 |     152 B |        6.33 |
