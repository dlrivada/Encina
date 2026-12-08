```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 12.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddEncinaCdc_Registration     | 450.03 ns | 16.195 ns | 0.888 ns |  4.65 |    0.02 | 0.0114 |     976 B |        2.60 |
| BuildConfigurationFluentChain |  96.77 ns |  6.802 ns | 0.373 ns |  1.00 |    0.00 | 0.0044 |     376 B |        1.00 |
