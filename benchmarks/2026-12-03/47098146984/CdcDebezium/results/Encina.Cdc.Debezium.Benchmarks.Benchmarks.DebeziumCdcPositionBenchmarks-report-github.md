```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.534 ns | 1.667 ns | 0.0914 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 67.980 ns | 5.993 ns | 0.3285 ns |  7.97 |    0.08 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 51.899 ns | 6.455 ns | 0.3538 ns |  6.08 |    0.07 | 0.0018 |     152 B |        6.33 |
